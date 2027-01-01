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
public sealed class InsertReturnBeforeLocalFunctionCodeFixTests
    : BaseCodeFixTests<LocalFunctionTailAnalyzer, InsertReturnBeforeLocalFunctionCodeFix>
{
    public InsertReturnBeforeLocalFunctionCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = InsertReturnBeforeLocalFunctionCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task InsertReturnBeforeLocalFunction()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Local();

                    void [|Local|]()
                    {
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Local();
                    return;

                    void Local()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task AsyncMethod_GainsReturn()
    {
        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await Task.Yield();
                    void [|Local|]()
                    {
                    }
                }
            }
            """,
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await Task.Yield();
                    return;
                    void Local()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ReturnInsertedBeforeFirstOfTwoLocalFunctions()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    One();
                    Two();

                    void [|One|]()
                    {
                    }

                    void Two()
                    {
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    One();
                    Two();
                    return;

                    void One()
                    {
                    }

                    void Two()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task BatchFix_BothMethodsGainReturn()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void First()
                {
                    void [|One|]()
                    {
                    }
                }

                public void Second()
                {
                    void [|Two|]()
                    {
                    }
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void First()
                {
                    return;
                    void One()
                    {
                    }
                }

                public void Second()
                {
                    return;
                    void Two()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonVoidMethod_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public int Run()
                {
                    void Local()
                    {
                    }

                    return 0;
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task NonAsyncTaskMethod_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Run(bool condition)
                {
                    if (condition)
                    {
                        return Task.CompletedTask;
                    }
                    else
                    {
                        return Task.FromException(new Exception());
                    }

                    void Local()
                    {
                    }
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task NonVoidMethodAtTail_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public int Run(bool condition)
                {
                    if (condition)
                    {
                        return 1;
                    }
                    else
                    {
                        return 0;
                    }

                    void Local()
                    {
                    }
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task NonAsyncValueTaskMethod_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask Run(bool condition)
                {
                    if (condition)
                    {
                        return ValueTask.CompletedTask;
                    }
                    else
                    {
                        return ValueTask.FromException(new Exception());
                    }

                    void Local()
                    {
                    }
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task CodeAfterLocalFunctions_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Local()
                    {
                    }

                    System.Console.WriteLine("done");
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    private static async Task<List<CodeAction>> CollectActionsAsync(string source)
    {
        var (_, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
        var diagnostics = await compilation!
            .WithAnalyzers([new LocalFunctionTailAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        var diagnostic = diagnostics.Single(static d => d.Id == "FXL0102");

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new InsertReturnBeforeLocalFunctionCodeFix().RegisterCodeFixesAsync(context);
        return actions;
    }
}

