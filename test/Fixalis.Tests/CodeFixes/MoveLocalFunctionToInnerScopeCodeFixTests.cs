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
public sealed class MoveLocalFunctionToInnerScopeCodeFixTests
    : BaseCodeFixTests<LocalFunctionScopeAnalyzer, MoveLocalFunctionToInnerScopeCodeFix>
{
    public MoveLocalFunctionToInnerScopeCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = MoveLocalFunctionToInnerScopeCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task SingleIfBlock_MovesDeclaration()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void [|Local|]()
                    {
                    }

                    if (condition)
                    {
                        Local();
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    if (condition)
                    {
                        void Local()
                        {
                        }
                        Local();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LoopBody_ReceivesDeclaration()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void [|Local|]()
                    {
                    }

                    for (int i = 0; i < 1; i++)
                    {
                        Local();

                        if (condition)
                        {
                            Local();
                        }
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    for (int i = 0; i < 1; i++)
                    {
                        void Local()
                        {
                        }
                        Local();

                        if (condition)
                        {
                            Local();
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task BatchFix_TwoMethods()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void First(bool condition)
                {
                    void [|One|]()
                    {
                    }

                    if (condition)
                    {
                        One();
                    }
                }

                public void Second(bool condition)
                {
                    void [|Two|]()
                    {
                    }

                    if (condition)
                    {
                        Two();
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void First(bool condition)
                {
                    if (condition)
                    {
                        void One()
                        {
                        }
                        One();
                    }
                }

                public void Second(bool condition)
                {
                    if (condition)
                    {
                        void Two()
                        {
                        }
                        Two();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Recursive_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void Local()
                    {
                        Local();
                    }

                    if (condition)
                    {
                        Local();
                    }
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task CrlfAndWhitespaceOnlyBlankLine_PreservesLineEndings()
    {
        string source = string.Join("\r\n", [
            "namespace Example;",
            "",
            "public class Program",
            "{",
            "    public void Run(bool condition)",
            "    {",
            "        void Local()",
            "        {",
            "        }",
            "  ",
            "        if (condition)",
            "        {",
            "            Local();",
            "        }",
            "    }",
            "}",
            ""]);
        string expected = string.Join("\r\n", [
            "namespace Example;",
            "",
            "public class Program",
            "{",
            "    public void Run(bool condition)",
            "    {",
            "        if (condition)",
            "        {",
            "            void Local()",
            "            {",
            "            }",
            "            Local();",
            "        }",
            "    }",
            "}",
            ""]);

        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);
        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
            var diagnostics = await compilation!
                .WithAnalyzers([new LocalFunctionScopeAnalyzer()])
                .GetAnalyzerDiagnosticsAsync();
            var diagnostic = diagnostics.Single(static d => d.Id == "FXL0103");

            var actions = new List<CodeAction>();
            var context = new CodeFixContext(
                document,
                diagnostic,
                (action, _) => actions.Add(action),
                CancellationToken.None);
            await new MoveLocalFunctionToInnerScopeCodeFix().RegisterCodeFixesAsync(context);

            await Assert.That(actions.Count).IsEqualTo(1);
            var operations = await actions[0].GetOperationsAsync(CancellationToken.None);
            var apply = operations.OfType<ApplyChangesOperation>().Single();
            var changedDocument = apply.ChangedSolution.GetDocument(document.Id)!;
            string text = (await changedDocument.GetTextAsync(CancellationToken.None)).ToString();

            await Assert.That(text).IsEqualTo(expected);
        }
    }

    [Test]
    public async Task TwoNestedBlocks_MovesDeclaration()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool first, bool second)
                {
                    void [|Local|]()
                    {
                    }

                    if (first)
                    {
                        if (second)
                        {
                            Local();
                        }
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run(bool first, bool second)
                {
                    if (first)
                    {
                        if (second)
                        {
                            void Local()
                            {
                            }
                            Local();
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ThreeNestedBlocks_MovesDeclaration()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool first, bool second, bool third)
                {
                    void [|Local|]()
                    {
                    }

                    if (first)
                    {
                        if (second)
                        {
                            if (third)
                            {
                                Local();
                            }
                        }
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run(bool first, bool second, bool third)
                {
                    if (first)
                    {
                        if (second)
                        {
                            if (third)
                            {
                                void Local()
                                {
                                }
                                Local();
                            }
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MovesAttributesGenericsParametersAndBody()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition, int seed)
                {
                    [Mark]
                    void [|Local|]<T>(T input, int count)
                    {
                        int total = count + seed;
                        System.Console.WriteLine(input);
                        System.Console.WriteLine(total);
                    }

                    if (condition)
                    {
                        Local("value", 3);
                    }
                }
            }

            public sealed class MarkAttribute : System.Attribute
            {
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition, int seed)
                {
                    if (condition)
                    {
                        [Mark]
                        void Local<T>(T input, int count)
                        {
                            int total = count + seed;
                            System.Console.WriteLine(input);
                            System.Console.WriteLine(total);
                        }
                        Local("value", 3);
                    }
                }
            }

            public sealed class MarkAttribute : System.Attribute
            {
            }
            """);
    }

    [Test]
    public async Task LocalFunctionWithNestedLocalFunctions_MovesInTandem()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void [|Local|]()
                    {
                        int captured = 1;
                        void Inner()
                        {
                            System.Console.WriteLine(captured);
                        }
                        Inner();
                    }

                    if (condition)
                    {
                        Local();
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    if (condition)
                    {
                        void Local()
                        {
                            int captured = 1;
                            void Inner()
                            {
                                System.Console.WriteLine(captured);
                            }
                            Inner();
                        }
                        Local();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ActionTitles_UseTheLocalFunctionName()
    {
        var first = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void Helper()
                    {
                    }

                    if (condition)
                    {
                        Helper();
                    }
                }
            }
            """);

        var second = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void Compute()
                    {
                    }

                    if (condition)
                    {
                        Compute();
                    }
                }
            }
            """);

        await Assert.That(first.Single().Title)
            .IsEqualTo("Move 'Helper' into the inner block");
        await Assert.That(second.Single().Title)
            .IsEqualTo("Move 'Compute' into the inner block");
    }

    private static async Task<List<CodeAction>> CollectActionsAsync(string source)
    {
        var (_, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
        var diagnostics = await compilation!
            .WithAnalyzers([new LocalFunctionScopeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        var diagnostic = diagnostics.FirstOrDefault(static d => d.Id == "FXL0103");
        if (diagnostic is null)
        {
            return [];
        }

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new MoveLocalFunctionToInnerScopeCodeFix().RegisterCodeFixesAsync(context);
        return actions;
    }
}

