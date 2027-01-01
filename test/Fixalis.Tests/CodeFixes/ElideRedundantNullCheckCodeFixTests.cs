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
public sealed class ElideRedundantNullCheckCodeFixTests
    : BaseCodeFixTests<RedundantNullCheckAnalyzer, ElideRedundantNullCheckCodeFix>
{
    public ElideRedundantNullCheckCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = ElideRedundantNullCheckCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task ElidesPositiveGuard()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if (value != [|null|])
                    {
                        Console.WriteLine(value);
                    }
                }
            }
            """,
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task ElidesPositiveGuardWithNullOnTheLeft()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if ([|null|] != value)
                    {
                        Console.WriteLine(value);
                    }
                }
            }
            """,
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task ElidesParenthesizedPositiveGuard()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if ((value != [|null|]))
                    {
                        Console.WriteLine(value);
                    }
                }
            }
            """,
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task BatchElidesTwoGuards()
    {
        var sources = new TestSourceFile[]
        {
            new("First.cs",
                """
                #nullable enable

                using System;

                namespace Example;

                public class First
                {
                    public void Check(string value)
                    {
                        if (value != [|null|])
                        {
                            Console.WriteLine(value);
                        }
                    }
                }
                """),
            new("Second.cs",
                """
                #nullable enable

                using System;

                namespace Example;

                public class Second
                {
                    public void Check(string value)
                    {
                        if (value != [|null|])
                        {
                            Console.WriteLine(value);
                        }
                    }
                }
                """),
        };

        var fixedSources = new TestSourceFile[]
        {
            new("First.cs",
                """
                #nullable enable

                using System;

                namespace Example;

                public class First
                {
                    public void Check(string value)
                    {
                        Console.WriteLine(value);
                    }
                }
                """),
            new("Second.cs",
                """
                #nullable enable

                using System;

                namespace Example;

                public class Second
                {
                    public void Check(string value)
                    {
                        Console.WriteLine(value);
                    }
                }
                """),
        };

        await TestBatchCodeFixAsync(sources, fixedSources);
    }

    [Test]
    public async Task BatchElidesTwoGuardsInOneBlock()
    {
        await TestBatchCodeFixAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string first, string second)
                {
                    if (first != [|null|])
                    {
                        Console.WriteLine(first);
                    }

                    if (second != [|null|])
                    {
                        Console.WriteLine(second);
                    }
                }
            }
            """,
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string first, string second)
                {
                    Console.WriteLine(first);

                    Console.WriteLine(second);
                }
            }
            """);
    }

    [Test]
    public async Task LiftsMultipleStatementsWithTrivia()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if (value != [|null|])
                    {
                        // Guarded work.
                        Console.WriteLine(value);
                        Console.WriteLine(value.Length);
                    }
                }
            }
            """,
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    // Guarded work.
                    Console.WriteLine(value);
                    Console.WriteLine(value.Length);
                }
            }
            """);
    }

    [Test]
    public async Task ConditionWithElse_OffersNoAction()
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public int Check(string value)
                {
                    if (value != null)
                    {
                        return 1;
                    }
                    else
                    {
                        return 0;
                    }
                }
            }
            """,
            CancellationToken.None);

        using (workspace)
        {
            var actions = await CollectActionsAsync(document);
            await Assert.That(actions).IsEmpty();
        }
    }

    [Test]
    public async Task NegativeGuard_OffersNoAction()
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if (value == null)
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """,
            CancellationToken.None);

        using (workspace)
        {
            var actions = await CollectActionsAsync(document);
            await Assert.That(actions).IsEmpty();
        }
    }

    [Test]
    public async Task ActionTitles_UseTheGuardedExpression()
    {
        var titles = new List<string>();

        foreach (string name in new[] { "first", "second" })
        {
            var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
                $$"""
                #nullable enable

                using System;

                namespace Example;

                public class Program
                {
                    public void Check(string {{name}})
                    {
                        if ({{name}} != null)
                        {
                            Console.WriteLine({{name}});
                        }
                    }
                }
                """,
                CancellationToken.None);

            using (workspace)
            {
                var actions = await CollectActionsAsync(document);
                titles.Add(actions.Single().Title);
            }
        }

        await Assert.That(string.Join("|", titles))
            .IsEqualTo("Elide the redundant null check on 'first'|Elide the redundant null check on 'second'");
    }

    private static async Task<List<CodeAction>> CollectActionsAsync(Document document)
    {
        var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
        var diagnostics = await compilation!
            .WithAnalyzers([new RedundantNullCheckAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        var diagnostic = diagnostics.Single(static d => d.Id == "FXL0018");

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new ElideRedundantNullCheckCodeFix().RegisterCodeFixesAsync(context);
        return actions;
    }
}

