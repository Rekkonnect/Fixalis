// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AsyncVoidDelegateAnalyzerTests
    : BaseDiagnosticTests<AsyncVoidDelegateAnalyzer>
{
    [Test]
    public async Task ListForEachWithAsyncBody_Reports()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(List<int> items)
                {
                    items.ForEach([|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ParallelForEachWithAsyncBody_Reports()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(int[] items)
                {
                    Parallel.ForEach(items, [|async item => await HandleAsync(item)|]);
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
    public async Task SelectWithAsyncBody_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public IEnumerable<Task> Run(List<int> items)
                {
                    return items.Select(async item => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task EventSubscriptionWithAsyncHandler_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public event EventHandler? Changed;

                public void Run()
                {
                    Changed += async (sender, args) => await HandleAsync();
                }

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task ForEachAsyncWaitsItsBody_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Run(int[] items)
                {
                    await Parallel.ForEachAsync(items, async (item, token) => await HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task NamedArgumentWithAsyncBody_Reports()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(List<int> items)
                {
                    items.ForEach(action: [|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ParamsDelegateArguments_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(int[] items)
                {
                    Iterate(
                        items,
                        async item => await HandleAsync(item),
                        async item => await HandleAsync(item));
                }

                private static void Iterate(int[] items, params Action<int>[] actions)
                {
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task TwoForEachCalls_ReportEach()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(List<int> first, List<int> second)
                {
                    first.ForEach([|async item => await HandleAsync(item)|]);
                    second.ForEach([|async item => await HandleAsync(item)|]);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }
}

