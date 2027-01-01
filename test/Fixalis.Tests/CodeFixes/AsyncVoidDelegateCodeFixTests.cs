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
public sealed class AsyncVoidDelegateCodeFixTests
    : BaseCodeFixTests<AsyncVoidDelegateAnalyzer, AsyncVoidDelegateCodeFix>
{
    [Test]
    public async Task ListForEach_SequentialFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    items.ForEach([|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    var tasks = items.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ListForEach_ParallelFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.ParallelEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    items.ForEach([|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    await Parallel.ForEachAsync(items, async (item, cancellationToken) => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ArrayForEach_SequentialFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    Array.ForEach(items, [|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System;
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    var tasks = items.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ParallelForEach_ParallelFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.ParallelEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    Parallel.ForEach(items, [|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    await Parallel.ForEachAsync(items, async (item, cancellationToken) => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task DefaultedTokenParameterIsPassed()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.ParallelEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    Parallel.ForEach(items, [|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(
                    int item,
                    CancellationToken cancellationToken = default)
                    => Task.Delay(item, cancellationToken);
            }
            """,
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    await Parallel.ForEachAsync(items, async (item, cancellationToken) => await HandleAsync(item, cancellationToken));
                }

                private static Task HandleAsync(
                    int item,
                    CancellationToken cancellationToken = default)
                    => Task.Delay(item, cancellationToken);
            }
            """);
    }

    [Test]
    public async Task AddsLinqUsing()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(System.Collections.Generic.List<int> items)
                {
                    items.ForEach([|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(System.Collections.Generic.List<int> items)
                {
                    var tasks = items.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task BatchAppliesToTwoCalls()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items, List<int> others)
                {
                    {
                        items.ForEach([|async item => await HandleAsync(item)|]);
                    }

                    {
                        others.ForEach([|async item => await HandleAsync(item)|]);
                    }
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items, List<int> others)
                {
                    {
                        var tasks = items.Select(item => HandleAsync(item)).ToList();
                        await Task.WhenAll(tasks);
                    }

                    {
                        var tasks = others.Select(item => HandleAsync(item)).ToList();
                        await Task.WhenAll(tasks);
                    }
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task BlockBody_SequentialFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    items.ForEach([|async item =>
                    {
                        await HandleAsync(item);
                    }|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    var tasks = items.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task NonScopedIteration_UsesDistinctTaskLists()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items, List<int> others)
                {
                    items.ForEach([|async item => await HandleAsync(item)|]);
                    others.ForEach([|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items, List<int> others)
                {
                    var tasks = items.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                    var tasks2 = others.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks2);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ResultReturningBody_SequentialFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    items.ForEach([|async item => await LoadAsync(item)|]);
                }

                private static Task<int> LoadAsync(int item) => Task.FromResult(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    var tasks = items.Select(item => LoadAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                }

                private static Task<int> LoadAsync(int item) => Task.FromResult(item);
            }
            """);
    }

    [Test]
    public async Task SameBlockBatch_ResultTasks_AreMaterialized()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items, List<int> others)
                {
                    items.ForEach([|async item => await LoadAsync(item)|]);
                    others.ForEach([|async item => await LoadAsync(item)|]);
                }

                private static Task<int> LoadAsync(int item) => Task.FromResult(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items, List<int> others)
                {
                    var tasks = items.Select(item => LoadAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                    var tasks2 = others.Select(item => LoadAsync(item)).ToList();
                    await Task.WhenAll(tasks2);
                }

                private static Task<int> LoadAsync(int item) => Task.FromResult(item);
            }
            """);
    }

    [Test]
    public async Task GlobalLinqUsing_IsNotDuplicated()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            global using System.Linq;

            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    items.ForEach([|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            global using System.Linq;

            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    var tasks = items.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task AccessorContext_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public List<int> Items { get; } = [];

                public Task Run
                {
                    get
                    {
                        Items.ForEach(async item => await HandleAsync(item));
                        return Task.CompletedTask;
                    }
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ConditionalReceiver_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> first, List<int> second, bool flag)
                {
                    (flag ? first : second).ForEach(async item => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task AsyncLocalFunctionContext_SequentialFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task RunAsync(List<int> items)
                {
                    async Task RunCoreAsync()
                    {
                        items.ForEach([|async item => await HandleAsync(item)|]);
                    }

                    return RunCoreAsync();
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public Task RunAsync(List<int> items)
                {
                    async Task RunCoreAsync()
                    {
                        var tasks = items.Select(item => HandleAsync(item)).ToList();
                        await Task.WhenAll(tasks);
                    }

                    return RunCoreAsync();
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ParallelForEachWithOptions_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    Parallel.ForEach(
                        items,
                        new ParallelOptions(),
                        async item => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task StatementOnSameLineAsIf_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items, bool flag)
                {
                    if (flag) items.ForEach(async item => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task AwaitedMember_ParallelFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.ParallelEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private Task Pending => Task.Delay(1);

                public async Task RunAsync(int[] items)
                {
                    Parallel.ForEach(items, [|async item => await Pending|]);
                }
            }
            """,
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private Task Pending => Task.Delay(1);

                public async Task RunAsync(int[] items)
                {
                    await Parallel.ForEachAsync(items, async (item, cancellationToken) => await Pending);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncLambdaContext_SequentialFix()
    {
        Test.CodeActionEquivalenceKey = AsyncVoidDelegateCodeFix.SequentialEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(List<int> items)
                {
                    Func<Task> run = async () =>
                    {
                        items.ForEach([|async item => await HandleAsync(item)|]);
                    };
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """,
            """
            using System;
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Run(List<int> items)
                {
                    Func<Task> run = async () =>
                    {
                        var tasks = items.Select(item => HandleAsync(item)).ToList();
                        await Task.WhenAll(tasks);
                    };
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task StaticallyImportedForEach_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Threading.Tasks;
            using static System.Array;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(int[] items)
                {
                    ForEach(items, async item => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task SynchronousBody_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Run(List<int> items)
                {
                    items.ForEach(item => Handle(item));
                }

                private static void Handle(int item)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NonAsyncMethod_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(List<int> items)
                {
                    items.ForEach(async item => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task MultiStatementBody_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(List<int> items)
                {
                    items.ForEach(async item =>
                    {
                        await HandleAsync(item);
                        await HandleAsync(item);
                    });
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ContinueWith_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(Task task)
                {
                    task.ContinueWith(async previous => await HandleAsync(1));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    private static async Task AssertRegistersNoCodeActionAsync(string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");

            var diagnostics = (await compilation
                    .WithAnalyzers([new AsyncVoidDelegateAnalyzer()])
                    .GetAnalyzerDiagnosticsAsync(CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0106")
                .ToImmutableArray();

            await Assert.That(diagnostics.Length).IsEqualTo(1);

            var actions = new List<CodeAction>();
            var provider = new AsyncVoidDelegateCodeFix();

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

