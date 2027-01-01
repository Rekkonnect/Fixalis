// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnobservedTaskResultAnalyzerTests
    : BaseDiagnosticTests<UnobservedTaskResultAnalyzer>
{
    [Test]
    public async Task TaskLocalNeverUsed_Reports()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var [|task|] = HandleAsync();
                }

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task TaskCollectionNeverEnumerated_Reports()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(List<int> items)
                {
                    var [|tasks|] = items.Select(item => HandleAsync(item));
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task ValueTaskLocal_Reports()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var [|result|] = FetchAsync();
                }

                private static ValueTask<int> FetchAsync() => new(42);
            }
            """);
    }

    [Test]
    public async Task AwaitedValueTask_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Run()
                {
                    var result = FetchAsync();
                    await result;
                }

                private static ValueTask<int> FetchAsync() => new(42);
            }
            """);
    }

    [Test]
    public async Task CustomAwaitableLocal_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var [|work|] = FetchAsync();
                }

                private static CustomAwaitable FetchAsync() => new();
            }

            public sealed class CustomAwaitable
            {
                public CustomAwaiter GetAwaiter() => new();
            }

            public sealed class CustomAwaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;

                public void GetResult() { }

                public void OnCompleted(Action continuation) { }

                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task AwaitedCustomAwaitable_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Run()
                {
                    var work = FetchAsync();
                    await work;
                }

                private static CustomAwaitable FetchAsync() => new();
            }

            public sealed class CustomAwaitable
            {
                public CustomAwaiter GetAwaiter() => new();
            }

            public sealed class CustomAwaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;

                public void GetResult() { }

                public void OnCompleted(Action continuation) { }

                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task StatusRead_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var [|task|] = HandleAsync();
                    Console.WriteLine(task.Status);
                }

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task AwaitedLocal_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Run()
                {
                    var task = HandleAsync();
                    await task;
                }

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task ReturnedLocal_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Run()
                {
                    var task = HandleAsync();
                    return task;
                }

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task PassedToWhenAll_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Run()
                {
                    var task = HandleAsync();
                    await Task.WhenAll(task);
                }

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task AwaitedCollection_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Run(List<int> items)
                {
                    var tasks = items.Select(item => HandleAsync(item)).ToList();
                    await Task.WhenAll(tasks);
                }

                private static Task HandleAsync(int item) => Task.Delay(item);
            }
            """);
    }

    [Test]
    public async Task NonTaskLocal_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var value = Compute();
                }

                private static int Compute() => 42;
            }
            """);
    }

    [Test]
    public async Task TaskFieldNeverObserved_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private readonly Task _task = HandleAsync();

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task TwoUnobservedLocals_ReportEach()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var [|first|] = HandleAsync();
                    var [|second|] = HandleAsync();
                }

                private static Task HandleAsync() => Task.Delay(1);
            }
            """);
    }
}

