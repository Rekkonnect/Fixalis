// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class NameTupleFieldsCodeFixTests
    : BaseCodeFixTests<PreferNamedTupleFieldsAnalyzer, NameTupleFieldsCodeFix>
{
    public NameTupleFieldsCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = NameTupleFieldsCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task UnnamedFields_GetInferredNames()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, string) [|pair|] = (1, "a");
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int Id, string Text) pair = (1, "a");
            }
            """);
    }

    [Test]
    public async Task RepeatedTypes_GetDistinctNames()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, int) [|First|] = (1, 2);

                public (int, int) [|Second|] = (3, 4);
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int Id, int Number) First = (1, 2);

                public (int Id, int Number) Second = (3, 4);
            }
            """);
    }

    [Test]
    public async Task ExistingName_IsKept()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int x, int) [|values|] = (1, 2);
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int x, int Number) values = (1, 2);
            }
            """);
    }

    [Test]
    public async Task InitializerNames_AreKept()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, string) [|pair|] = (id: 1, text: "a");
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int id, string text) pair = (id: 1, text: "a");
            }
            """);
    }

    [Test]
    public async Task KeyShapedMember_PrefersKey()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (string, int) [|lookup|] = ("a", 1);
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (string Key, int Number) lookup = ("a", 1);
            }
            """);
    }

    [Test]
    public async Task Parameter_AndReturnType_GetNames()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, string) [|GetValues|]((int, int) [|value|])
                {
                    return (1, "a");
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int Id, string Text) GetValues((int Id, int Number) value)
                {
                    return (1, "a");
                }
            }
            """);
    }


    [Test]
    public async Task BatchFix_TwoDeclarations()
    {
        await TestBatchCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, string) [|pair|] = (1, "a");

                public (int, string) [|other|] = (2, "b");
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int Id, string Text) pair = (1, "a");

                public (int Id, string Text) other = (2, "b");
            }
            """);
    }

    [Test]
    public async Task PropertyType_GetsNames()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, string) [|Pair|] => [|(1, "a")|];
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int Id, string Text) Pair => (1, "a");
            }
            """);
    }

    [Test]
    public async Task IndexerType_GetsNames()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, string) [|this|][int index] => [|(index, "a")|];
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int Id, string Text) this[int index] => (index, "a");
            }
            """);
    }

    [Test]
    public async Task OperatorReturnType_RegistersNoAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            namespace Example;

            public class Program
            {
                public static (int, string) operator +(Program left, Program right) => (1, "a");
            }
            """);

        await Assert.That(diagnostics.Count).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task NestedTuple_NamesInnerAndOuterElements()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public ((int, string), bool) [|pair|] = ((1, "a"), true);
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public ((int Id, string Text) Value, bool Value2) pair = ((1, "a"), true);
            }
            """);
    }

    [Test]
    public async Task NamedTuple_NoDiagnostic()
    {
        // Every element already has a name, so the rule is silent and the fix
        // has nothing to offer.
        const string source = """
            namespace Example;

            public class Program
            {
                public (int Id, string Text) Pair = (1, "a");
            }
            """;

        await TestCodeFixAsync(source, source);
    }

    private static async Task<(List<Diagnostic> Diagnostics, List<CodeAction> Actions)> AnalyzeAsync(
        string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");
            var diagnostics = (await compilation
                    .WithAnalyzers([new PreferNamedTupleFieldsAnalyzer()])
                    .GetAnalyzerDiagnosticsAsync(CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0023")
                .ToList();

            var actions = new List<CodeAction>();
            var provider = new NameTupleFieldsCodeFix();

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
}
