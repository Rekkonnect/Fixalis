// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class SyncTaskWaitAnalyzerTests
    : BaseDiagnosticTests<SyncTaskWaitAnalyzer>
{
    [Test]
    public async Task SimpleWait()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait()|];
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithCancellationToken()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting(CancellationToken cancellationToken)
                {
                    [|ActualAsync().Wait(cancellationToken)|];
                }
            
                public async Task ActualAsync()
                {
                    await Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task NormalAwaiting()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task ActualAsync()
                {
                    await Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithTimeout_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait(100)|];
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithTimeSpan_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait(TimeSpan.FromSeconds(1))|];
                }
            }
            """);
    }

    [Test]
    public async Task WaitAll_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    Task.WaitAll(Task.Delay(1000));
                    Task.WaitAny(Task.Delay(1000));
                }
            }
            """);
    }

    [Test]
    public async Task CustomWaitMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Waiter
            {
                public void Wait()
                {
                }
            }

            public class Program
            {
                public void BlockingWaiting()
                {
                    new Waiter().Wait();
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedWait_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting() => [|Task.Delay(1000).Wait()|];
            }
            """);
    }

    [Test]
    public async Task WaitInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    void Local()
                    {
                        [|Task.Delay(1000).Wait()|];
                    }

                    Local();
                }
            }
            """);
    }

    [Test]
    public async Task WaitInPropertyGetter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private readonly Task _task = Task.Delay(1000);

                public bool IsCompleted
                {
                    get
                    {
                        [|_task.Wait()|];
                        return _task.IsCompleted;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleWaits_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait()|];
                    [|Task.Run(() => 1).Wait()|];
                }
            }
            """);
    }

    [Test]
    public async Task ResultOnTaskInAsyncMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> RunAsync()
                {
                    Task<int> task = GetAsync();
                    return [|task.Result|];
                }

                private static Task<int> GetAsync() => Task.FromResult(1);
            }
            """);
    }

    [Test]
    public async Task ResultOnValueTaskInAsyncMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> RunAsync()
                {
                    ValueTask<int> task = GetAsync();
                    return [|task.Result|];
                }

                private static ValueTask<int> GetAsync() => new(1);
            }
            """);
    }

    [Test]
    public async Task ResultOnCustomAwaitableInAsyncMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    var work = new CustomAwaitable();
                    _ = [|work.Result|];
                    await Task.CompletedTask;
                }
            }

            public sealed class CustomAwaitable
            {
                public int Result => 42;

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
    public async Task ResultOnCustomAwaitableInAwaitableReturningMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task<int> Run()
                {
                    var work = new CustomAwaitable();
                    return Task.FromResult([|work.Result|]);
                }
            }

            public sealed class CustomAwaitable
            {
                public int Result => 42;

                public CustomAwaiter GetAwaiter() => new();
            }

            public sealed class CustomAwaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;

                public int GetResult() => 42;

                public void OnCompleted(Action continuation) { }

                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task GetAwaiterGetResultInAsyncMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    Task task = GetAsync();
                    [|task.GetAwaiter().GetResult()|];
                }

                private static Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task GetAwaiterGetResultOnCustomAwaiterInAsyncMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    var work = new CustomAwaitable();
                    [|work.GetAwaiter().GetResult()|];
                    await Task.CompletedTask;
                }
            }

            public sealed class CustomAwaitable
            {
                public CustomAwaiter GetAwaiter() => new();
            }

            public sealed class CustomAwaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;

                public int GetResult() => 42;

                public void OnCompleted(Action continuation) { }

                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task GetAwaiterGetResultOnCustomAwaiterInAwaitableReturningMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Run()
                {
                    var work = new CustomAwaitable();
                    [|work.GetAwaiter().GetResult()|];
                    return Task.CompletedTask;
                }
            }

            public sealed class CustomAwaitable
            {
                public CustomAwaiter GetAwaiter() => new();
            }

            public sealed class CustomAwaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;

                public int GetResult() => 42;

                public void OnCompleted(Action continuation) { }

                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task ResultInAwaitableReturningMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task<int> Run()
                {
                    Task<int> task = GetAsync();
                    return Task.FromResult([|task.Result|]);
                }

                private static Task<int> GetAsync() => Task.FromResult(1);
            }
            """);
    }

    [Test]
    public async Task ResultInSyncValueMethod_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public int Run()
                {
                    Task<int> task = GetAsync();
                    return task.Result;
                }

                private static Task<int> GetAsync() => Task.FromResult(1);
            }
            """);
    }

    [Test]
    public async Task ResultOnNonAwaitableType_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    var holder = new Holder();
                    _ = holder.Result;
                    await Task.CompletedTask;
                }
            }

            public sealed class Holder
            {
                public int Result => 1;
            }
            """);
    }

    [Test]
    public async Task ResultOnCustomAwaitableInSyncValueMethod_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int Run()
                {
                    var work = new CustomAwaitable();
                    return work.Result;
                }
            }

            public sealed class CustomAwaitable
            {
                public int Result => 42;

                public CustomAwaiter GetAwaiter() => new();
            }

            public sealed class CustomAwaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;

                public int GetResult() => 42;

                public void OnCompleted(Action continuation) { }

                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task GetAwaiterGetResultOnCustomAwaiterInSyncValueMethod_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int Run()
                {
                    var work = new CustomAwaitable();
                    return work.GetAwaiter().GetResult();
                }
            }

            public sealed class CustomAwaitable
            {
                public CustomAwaiter GetAwaiter() => new();
            }

            public sealed class CustomAwaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;

                public int GetResult() => 42;

                public void OnCompleted(Action continuation) { }

                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task ConditionalAccessResult_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> RunAsync(Task<int>? task)
                {
                    return task?.Result ?? 0;
                }
            }
            """);
    }
}

