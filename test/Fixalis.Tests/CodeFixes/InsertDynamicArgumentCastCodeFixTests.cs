// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class InsertDynamicArgumentCastCodeFixTests
    : BaseCodeFixTests<DynamicCodeCouldBeStaticAnalyzer, InsertDynamicArgumentCastCodeFix>
{
    [Test]
    public async Task DynamicArgument_InsertsCast()
    {
        Test.CodeActionEquivalenceKey = InsertDynamicArgumentCastCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic y = 90;
                    var result = Result("key", [|y|]);
                }

                private static int Result(string key, int value) => value;
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic y = 90;
                    var result = Result("key", (int)y);
                }

                private static int Result(string key, int value) => value;
            }
            """);
    }

    [Test]
    public async Task InstanceMethodArgument_InsertsCast()
    {
        Test.CodeActionEquivalenceKey = InsertDynamicArgumentCastCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic y = 90;
                    var result = Consume("key", [|y|]);
                }

                private int Consume(string key, string value) => value.Length;
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic y = 90;
                    var result = Consume("key", (string)y);
                }

                private int Consume(string key, string value) => value.Length;
            }
            """);
    }

    [Test]
    public async Task ConditionalArgument_AddsParentheses()
    {
        Test.CodeActionEquivalenceKey = InsertDynamicArgumentCastCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(bool condition)
                {
                    dynamic first = 1;
                    dynamic second = 2;
                    var result = Result("key", [|condition ? first : second|]);
                }

                private static int Result(string key, int value) => value;
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process(bool condition)
                {
                    dynamic first = 1;
                    dynamic second = 2;
                    var result = Result("key", (int)(condition ? first : second));
                }

                private static int Result(string key, int value) => value;
            }
            """);
    }

    [Test]
    public async Task BatchArguments_InsertBothCasts()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = InsertDynamicArgumentCastCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic first = 1;
                    dynamic second = 2;
                    var firstResult = Sum([|first|], 1);
                    var secondResult = Sum([|second|], 2);
                }

                private static int Sum(int left, int right) => left + right;
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic first = 1;
                    dynamic second = 2;
                    var firstResult = Sum((int)first, 1);
                    var secondResult = Sum((int)second, 2);
                }

                private static int Sum(int left, int right) => left + right;
            }
            """);
    }

    [Test]
    public async Task ExplicitDynamicCastArgument_NoCodeFix()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic y = 90;
                    var result = Result("key", (int)y);
                }

                private static int Result(string key, int value) => value;
            }
            """);
    }

    [Test]
    public async Task ObjectParameter_NoCodeFix()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic y = 90;
                    var result = Result("key", y);
                }

                private static int Result(string key, object value) => value.GetHashCode();
            }
            """);
    }

    [Test]
    public async Task DynamicMemberContract_RegistersNoCodeAction()
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    value.GetAccess(1);
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");

            var diagnostics = (await compilation
                    .WithAnalyzers([new DynamicCodeCouldBeStaticAnalyzer()])
                    .GetAnalyzerDiagnosticsAsync(CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0028")
                .ToImmutableArray();

            await Assert.That(diagnostics.Length).IsEqualTo(1);

            var actions = new List<CodeAction>();
            var provider = new InsertDynamicArgumentCastCodeFix();

            foreach (var diagnostic in diagnostics)
            {
                var context = new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None);

                await provider.RegisterCodeFixesAsync(context);
            }

            await Assert.That(actions).IsEmpty();
        }
    }
}

