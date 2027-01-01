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
public sealed class MakeSymbolNullableCodeFixTests
    : BaseCodeFixTests<RedundantNullCheckAnalyzer, MakeSymbolNullableCodeFix>
{
    public MakeSymbolNullableCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = MakeSymbolNullableCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task MakesFieldNullable()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _value = "value";

                public bool IsNull()
                {
                    return _value == [|null|];
                }
            }
            """,
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string? _value = "value";

                public bool IsNull()
                {
                    return _value == null;
                }
            }
            """);
    }

    [Test]
    public async Task MakesParameterNullable()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public bool IsNull(string value)
                {
                    return value is [|null|];
                }
            }
            """,
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public bool IsNull(string? value)
                {
                    return value is null;
                }
            }
            """);
    }

    [Test]
    public async Task MakesPropertyNullable()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public string Value { get; set; } = "value";

                public bool IsNull()
                {
                    return Value == [|null|];
                }
            }
            """,
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public string? Value { get; set; } = "value";

                public bool IsNull()
                {
                    return Value == null;
                }
            }
            """);
    }

    [Test]
    public async Task BatchMakesTwoDeclarationsNullable()
    {
        var sources = new TestSourceFile[]
        {
            new("First.cs",
                """
                #nullable enable

                namespace Example;

                public class First
                {
                    private string _value = "first";

                    public bool IsNull()
                    {
                        return _value == [|null|];
                    }
                }
                """),
            new("Second.cs",
                """
                #nullable enable

                namespace Example;

                public class Second
                {
                    public bool IsNull(string value)
                    {
                        return value is [|null|];
                    }
                }
                """),
        };

        var fixedSources = new TestSourceFile[]
        {
            new("First.cs",
                """
                #nullable enable

                namespace Example;

                public class First
                {
                    private string? _value = "first";

                    public bool IsNull()
                    {
                        return _value == null;
                    }
                }
                """),
            new("Second.cs",
                """
                #nullable enable

                namespace Example;

                public class Second
                {
                    public bool IsNull(string? value)
                    {
                        return value is null;
                    }
                }
                """),
        };

        await TestBatchCodeFixAsync(sources, fixedSources);
    }

    [Test]
    public async Task ActionTitles_UseTheDeclaredSymbolName()
    {
        var fieldTitles = await CollectActionTitlesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _value = "value";

                public bool IsNull()
                {
                    return _value == null;
                }
            }
            """);

        var parameterTitles = await CollectActionTitlesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public bool IsNull(string label)
                {
                    return label is null;
                }
            }
            """);

        await Assert.That(fieldTitles.Single())
            .IsEqualTo("Make '_value' nullable");
        await Assert.That(parameterTitles.Single())
            .IsEqualTo("Make 'label' nullable");
    }

    [Test]
    public async Task NullableReference_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public bool IsNull(string? value)
                {
                    return value == null;
                }
            }
            """);
    }

    private static async Task<List<string>> CollectActionTitlesAsync(string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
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

            await new MakeSymbolNullableCodeFix().RegisterCodeFixesAsync(context);
            return actions.Select(static action => action.Title).ToList();
        }
    }
}

