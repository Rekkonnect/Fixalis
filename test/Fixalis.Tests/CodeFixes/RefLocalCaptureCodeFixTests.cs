// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.CodeFixes;
using Fixalis.Tests.Analyzers.DiagnosticReporting;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class RefLocalCaptureCodeFixTests
    : BaseCodeFixTests<NoOpAnalyzer, RefLocalCaptureCodeFix>
{
    [Test]
    public async Task WriteBackTemp()
    {
        Test.CodeActionEquivalenceKey = RefLocalCaptureCodeFix.WriteBackEquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Accumulate(int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    void Step(int i) => {|CS8175:slot|} += deltas[i];

                    for (var i = 0; i < deltas.Length; i++)
                        Step(i);
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                private static void Accumulate(int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    var local = slot;
                    void Step(int i) => local += deltas[i];

                    for (var i = 0; i < deltas.Length; i++)
                        Step(i);
                    slot = local;
                }
            }
            """);
    }

    [Test]
    public async Task FormalRefParameter()
    {
        Test.CodeActionEquivalenceKey = RefLocalCaptureCodeFix.FormalRefEquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Accumulate(int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    void Step(int i) => {|CS8175:slot|} += deltas[i];

                    for (var i = 0; i < deltas.Length; i++)
                        Step(i);
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                private static void Accumulate(int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    void Step(ref int target, int i) => target += deltas[i];

                    for (var i = 0; i < deltas.Length; i++)
                        Step(ref slot, i);
                }
            }
            """);
    }

    [Test]
    public async Task RefReturningFunctionFormalRef()
    {
        Test.CodeActionEquivalenceKey = RefLocalCaptureCodeFix.FormalRefEquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Run(int[] values)
                {
                    ref int slot = ref values[0];
                    ref int Pick() => ref {|CS8175:slot|};

                    var value = Pick();
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                private static void Run(int[] values)
                {
                    ref int slot = ref values[0];
                    ref int Pick(ref int target) => ref target;

                    var value = Pick(ref slot);
                }
            }
            """);
    }

    [Test]
    public async Task ReadOutsideFunction_OffersOnlyFormalRef()
    {
        var actions = await GetActionsAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Accumulate(int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    void Step(int i) => slot += deltas[i];

                    Step(1);
                    slot++;
                }
            }
            """);

        await Assert.That(actions.Count).IsEqualTo(1);
        await Assert.That(actions[0].Title).IsEqualTo("Pass the ref as a parameter");
    }

    [Test]
    public async Task MethodGroupReference_OffersNoAction()
    {
        var actions = await GetActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private static void Accumulate(int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    void Step(int i) => slot += deltas[i];

                    Action<int> step = Step;
                    step(1);
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ParameterlessFunction_FormalRef()
    {
        Test.CodeActionEquivalenceKey = RefLocalCaptureCodeFix.FormalRefEquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Run(int[] values)
                {
                    ref int slot = ref values[0];
                    void Step() => {|CS8175:slot|} += 1;

                    Step();
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                private static void Run(int[] values)
                {
                    ref int slot = ref values[0];
                    void Step(ref int target) => target += 1;

                    Step(ref slot);
                }
            }
            """);
    }

    [Test]
    public async Task InvocationInSwitchSection_WriteBack()
    {
        Test.CodeActionEquivalenceKey = RefLocalCaptureCodeFix.WriteBackEquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Run(int flag, int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    void Step() => {|CS8175:slot|} += deltas[0];

                    switch (flag)
                    {
                        case 1:
                            Step();
                            break;
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                private static void Run(int flag, int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    var local = slot;
                    void Step() => local += deltas[0];

                    switch (flag)
                    {
                        case 1:
                            Step();
                            slot = local;
                            break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task FunctionNeverInvoked_OffersNoAction()
    {
        var actions = await GetActionsAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Run(int[] values)
                {
                    ref int slot = ref values[0];
                    void Step() => slot += 1;
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task LambdaCapture_OffersNoAction()
    {
        var actions = await GetActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private static void Run(int[] values)
                {
                    ref int slot = ref values[0];
                    Action step = () => slot++;
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task BatchAcrossTwoDocuments()
    {
        Test.CodeActionEquivalenceKey = RefLocalCaptureCodeFix.WriteBackEquivalenceKey;

        var sources = new TestSourceFile[]
        {
            new("First.cs",
                """
                namespace Example;

                public class First
                {
                    public void Run(int[] values, int[] deltas)
                    {
                        ref int slot = ref values[0];
                        void Step(int i) => {|CS8175:slot|} += deltas[i];

                        Step(1);
                    }
                }
                """),
            new("Second.cs",
                """
                namespace Example;

                public class Second
                {
                    public void Run(int[] values, int[] deltas)
                    {
                        ref int slot = ref values[0];
                        void Step(int i) => {|CS8175:slot|} += deltas[i];

                        Step(1);
                    }
                }
                """),
        };

        var fixedSources = new TestSourceFile[]
        {
            new("First.cs",
                """
                namespace Example;

                public class First
                {
                    public void Run(int[] values, int[] deltas)
                    {
                        ref int slot = ref values[0];
                        var local = slot;
                        void Step(int i) => local += deltas[i];

                        Step(1);
                        slot = local;
                    }
                }
                """),
            new("Second.cs",
                """
                namespace Example;

                public class Second
                {
                    public void Run(int[] values, int[] deltas)
                    {
                        ref int slot = ref values[0];
                        var local = slot;
                        void Step(int i) => local += deltas[i];

                        Step(1);
                        slot = local;
                    }
                }
                """),
        };

        await TestCodeFixAsync(sources, fixedSources);
    }

    [Test]
    public async Task NoCapture_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                private static void Accumulate(int[] values, int[] deltas)
                {
                    ref int slot = ref values[0];
                    slot += deltas[0];
                }
            }
            """);
    }

    private static async Task<IReadOnlyList<CodeAction>> GetActionsAsync(string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");

            var diagnostics = compilation.GetDiagnostics()
                .Where(static diagnostic => diagnostic.Id is "CS8175")
                .ToArray();

            await Assert.That(diagnostics.Length).IsEqualTo(1);

            var actions = new List<CodeAction>();
            var provider = new RefLocalCaptureCodeFix();

            foreach (var diagnostic in diagnostics)
            {
                var context = new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None);

                await provider.RegisterCodeFixesAsync(context);
            }

            return actions;
        }
    }
}

