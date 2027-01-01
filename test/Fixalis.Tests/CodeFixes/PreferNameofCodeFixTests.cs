// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class PreferNameofCodeFixTests
    : BaseCodeFixTests<PreferNameofForReflectionAnalyzer, PreferNameofCodeFix>
{
    [Test]
    public async Task GetMethodWithTypeof_UsesNameof()
    {
        Test.CodeActionEquivalenceKey = PreferNameofCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetMethod([|"Run"|]);
                }
            }
            """,
            """
            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetMethod(nameof(Sample.Run));
                }
            }
            """);
    }

    [Test]
    public async Task GetPropertyWithTypeof_UsesNameof()
    {
        Test.CodeActionEquivalenceKey = PreferNameofCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            public class Sample
            {
                public string Name { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetProperty([|"Name"|]);
                }
            }
            """,
            """
            public class Sample
            {
                public string Name { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetProperty(nameof(Sample.Name));
                }
            }
            """);
    }

    [Test]
    public async Task GetFieldWithTypeof_UsesNameof()
    {
        Test.CodeActionEquivalenceKey = PreferNameofCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            public class Sample
            {
                public int Value;
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetField([|"Value"|]);
                }
            }
            """,
            """
            public class Sample
            {
                public int Value;
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetField(nameof(Sample.Value));
                }
            }
            """);
    }

    [Test]
    public async Task SealedGetTypeReceiver_UsesNameof()
    {
        Test.CodeActionEquivalenceKey = PreferNameofCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            public sealed class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process(Sample sample)
                {
                    sample.GetType().GetMethod([|"Run"|]);
                }
            }
            """,
            """
            public sealed class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process(Sample sample)
                {
                    sample.GetType().GetMethod(nameof(Sample.Run));
                }
            }
            """);
    }

    [Test]
    public async Task MissingMember_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetMethod("Missing");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task TypeVariableReceiver_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System;

            public class Program
            {
                public void Process(Type type)
                {
                    type.GetMethod("Run");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task GetEventWithTypeof_UsesNameof()
    {
        Test.CodeActionEquivalenceKey = PreferNameofCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            public class Sample
            {
                public event System.EventHandler Changed
                {
                    add { }
                    remove { }
                }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetEvent([|"Changed"|]);
                }
            }
            """,
            """
            public class Sample
            {
                public event System.EventHandler Changed
                {
                    add { }
                    remove { }
                }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetEvent(nameof(Sample.Changed));
                }
            }
            """);
    }

    [Test]
    public async Task SealedClassWithCustomGetType_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System;

            public class Other
            {
                public void Run()
                {
                }
            }

            public sealed class Sample
            {
                public new Type GetType() => typeof(Other);

                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process(Sample sample)
                {
                    sample.GetType().GetMethod("Run");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ArrayGetTypeReceiver_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            public class Program
            {
                public void Process(int[] values)
                {
                    values.GetType().GetMethod("GetLength");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task UnsealedGetTypeReceiver_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process(Sample sample)
                {
                    sample.GetType().GetMethod("Run");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task InaccessibleMember_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            public class Sample
            {
                private void Secret()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetMethod("Secret");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ConstStringArgument_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                private const string Name = "Run";

                public void Process()
                {
                    typeof(Sample).GetMethod(Name);
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task MemberOfDifferentKind_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            public class Sample
            {
                public int Value { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetMethod("Value");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ConditionalAccessReceiver_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            public class Sample
            {
                public void Run()
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample)?.GetMethod("Run");
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    private static async Task<(ImmutableArray<Diagnostic> Diagnostics, List<CodeAction> Actions)> AnalyzeAsync(
        string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");

            var compilationWithAnalyzers = compilation.WithAnalyzers(
                [new PreferNameofForReflectionAnalyzer()]);

            var diagnostics = (await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync(
                    CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0031")
                .ToImmutableArray();

            var actions = new List<CodeAction>();
            var provider = new PreferNameofCodeFix();

            foreach (var diagnostic in diagnostics)
            {
                var context = new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None);

                await provider.RegisterCodeFixesAsync(context);
            }

            return (diagnostics, actions);
        }
    }

    [Test]
    public async Task BatchFix_TwoUsages()
    {
        Test.CodeActionEquivalenceKey = PreferNameofCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            public class Sample
            {
                public void Run()
                {
                }

                public int Value { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetMethod([|"Run"|]);
                    typeof(Sample).GetProperty([|"Value"|]);
                }
            }
            """,
            """
            public class Sample
            {
                public void Run()
                {
                }

                public int Value { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    typeof(Sample).GetMethod(nameof(Sample.Run));
                    typeof(Sample).GetProperty(nameof(Sample.Value));
                }
            }
            """);
    }

}

