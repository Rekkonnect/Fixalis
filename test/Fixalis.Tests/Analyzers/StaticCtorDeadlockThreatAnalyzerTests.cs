// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class StaticCtorDeadlockThreatAnalyzerTests
    : BaseDiagnosticTests<StaticCtorDeadlockThreatAnalyzer>
{
    [Test]
    public async Task LockStatement_Lock()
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
                static Program()
                {
                    var @lock = new Lock();
                    [|lock|] (@lock)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockStatement_Object()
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
                static Program()
                {
                    var @lock = new object();
                    [|lock|] (@lock)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task InvokeLockMethods()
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
                static Program()
                {
                    var @lock = new Lock();
                    [|lock|] (@lock)
                    {
                        @lock.[|TryEnter()|];
                    }

                    @lock.[|TryEnter()|];
                    @lock.[|Enter()|];
                    @lock.[|EnterScope()|];
                    @lock.[|Exit()|];
                    var x = @lock.Equals(null!);
                    var y = @lock.IsHeldByCurrentThread;
                }
            }
            """);
    }

    [Test]
    public async Task InvokeMonitorMethods()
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
                static Program()
                {
                    var @lock = new object();
                    Monitor.[|Enter(@lock)|];
                    Monitor.[|TryEnter(@lock)|];
                    Monitor.[|Wait(@lock)|];
                    Monitor.[|Pulse(@lock)|];
                    Monitor.[|PulseAll(@lock)|];
                }
            }
            """);
    }

    [Test]
    public async Task InvokeTaskMethods()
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
                static Program()
                {
                    var result = Task.Run(() => 1).[|Result|];
                    Task.Run(() => 1).GetAwaiter().[|GetResult()|];
                    Task.Run(() => 1)
                        .ConfigureAwait(false).GetAwaiter().[|GetResult()|];
                    Task.Run(() => 1).[|RunSynchronously()|];
                    Task.Run(() => 1).[|Wait()|];

                    var taskString = Task.Delay(10).ToString();
                }
            }
            """);
    }

    [Test]
    public async Task InvokeAwaiterGetResultMethods()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                static Program()
                {
                    var result = Task.Run(() => 1).[|Result|];
                    Task.Run(() => 1).GetAwaiter().[|GetResult()|];
                    Task.Run(() => 1)
                        .ConfigureAwait(false).GetAwaiter().[|GetResult()|];
                    var awaiter = Task.Run(() => 1)
                        .ConfigureAwait(false).GetAwaiter();
                    awaiter.[|GetResult()|];

                    var awaitable = new ExampleAwaitableType();
                    var awaitableResult = awaitable.GetAwaiter().[|GetResult()|];
                    awaitable.AwaitThis().[|Wait()|];
            
                    var criticallyAwaitable = new ExampleCriticallyAwaitableType();
                    var criticallyAwaitableResult = criticallyAwaitable.GetAwaiter().[|GetResult()|];
                    criticallyAwaitable.AwaitThis().[|Wait()|];
                }
            }
            
            public sealed class ExampleAwaitableType
            {
                public async Task AwaitThis()
                {
                    await this;
                }
            
                public ExampleAwaiterType GetAwaiter() => new();
            }
            
            public sealed class ExampleAwaiterType : INotifyCompletion
            {
                public bool IsCompleted => false;
                public int GetResult() => 1;
                public void OnCompleted(Action continuation) { }
            }
            
            public sealed class ExampleCriticallyAwaitableType
            {
                public async Task AwaitThis()
                {
                    await this;
                }
            
                public ExampleCriticalAwaiterType GetAwaiter() => new();
            }
            
            public sealed class ExampleCriticalAwaiterType : ICriticalNotifyCompletion
            {
                public bool IsCompleted => false;
                public int GetResult() => 1;
                public void OnCompleted(Action continuation) { }
                public void UnsafeOnCompleted(Action continuation) { }
            }
            """);
    }

    [Test]
    public async Task InvokeThreadMethods()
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
                static Program()
                {
                    var s = new Thread((s) => { });
                    s.[|Join()|];
                    s.[|Join(1)|];
                    s.[|Join(TimeSpan.FromSeconds(1))|];
            
                    Thread.[|Yield()|];
                    Thread.[|SpinWait(1)|];

                    var name = s.Name;
                    s.Start();
                    s.Start(0);
                    s.Interrupt();

                    Thread.MemoryBarrier();
                }
            }
            """);
    }

    [Test]
    public async Task InvokeParallelMethods()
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
                static Program()
                {
                    Parallel.[|ForEach([1], s => { })|];
                    Parallel.[|For(1, 2, s => { })|];
                    Parallel.[|Invoke([])|];
                }
            }
            """);
    }

    [Test]
    public async Task InvokeParallelQueryMethods()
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
                static Program()
                {
                    var query = Enumerable.Range(0, 1).AsParallel();
                    query.[|ToList()|];
                    var x = query.[|Max()|];
                    var y = query.[|MaxBy(x => 1)|];
                    var en = query.[|AsEnumerable()|];
                    var s = query.ToString();
                    var t = query.GetType();
                    var hc = query.GetHashCode();
                    var e = query.Equals(null);
                }
            }
            """);
    }

    [Test]
    public async Task UseSynchronizationObjects_SemaphoreSlim()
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
                static Program()
                {
                    var sem = new SemaphoreSlim(0, 1);
                    sem.[|Wait()|];
                    var s = sem.ToString();
                    var t = sem.GetType();
                }
            }
            """);
    }

    [Test]
    public async Task UseSynchronizationObjects_WaitHandle()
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
                static Program()
                {
                    var sem = new SemaphoreSlim(0, 1);
                    sem.AvailableWaitHandle.[|WaitOne()|];
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInLocalMethod()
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
                static Program()
                {
                    [|SomeLocal()|];

                    static void SomeLocal()
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInSecondLocalMethod()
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
                static Program()
                {
                    [|SomeLocal2()|];

                    static void SomeLocal()
                    {
                        SomeLocal();
                    }
            
                    static void SomeLocal2()
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInRecursiveLocalMethod01()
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
                static Program()
                {
                    [|SomeLocal()|];

                    static void SomeLocal()
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                        if (sem.Release() > 0)
                        {
                            SomeLocal();
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInRecursiveLocalMethod02()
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
                static Program()
                {
                    [|SomeLocal()|];

                    static void SomeLocal()
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                        if (sem.Release() > 0)
                        {
                            SomeLocal2();
                        }
                    }
            
                    static void SomeLocal2()
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                        if (sem.Release() > 0)
                        {
                            SomeLocal();
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInNonRecursiveLocalMethodWithRecursive()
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
                static Program()
                {
                    Recursive();
                    [|Violating()|];
            
                    static void Violating()
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                    }

                    static void Recursive()
                    {
                        if (Environment.ProcessorCount > 1)
                        {
                            Recursive2();
                        }
                    }
            
                    static void Recursive2()
                    {
                        Recursive();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInLambdaFunction()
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
                static Program()
                {
                    var x = () =>
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                    };
                    [|x()|];
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInAnonymousFunction()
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
                static Program()
                {
                    Action x = delegate
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                    };
                    [|x()|];
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInAnonymousFunctionWithDeferredInitialization()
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
                static Program()
                {
                    Action x;
                    x = delegate
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.AvailableWaitHandle.WaitOne();
                    };
                    [|x()|];
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInAnonymousFunctionWithConditionalAssignment()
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
                static Program()
                {
                    Action? x = null;
                    if (Environment.ProcessorCount > 1)
                    {
                        x = delegate
                        {
                            var sem = new SemaphoreSlim(0, 1);
                            sem.AvailableWaitHandle.WaitOne();
                        };
                    }
                    x?.[|Invoke()|];
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInAnonymousFunctionWithConditionalInitialization()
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
                static Program()
                {
                    // A blocking delegate chosen at run time
                    Action? x = Environment.ProcessorCount > 1
                        ? delegate
                            {
                                var sem = new SemaphoreSlim(0, 1);
                                sem.AvailableWaitHandle.WaitOne();
                            }
                        : null;
                    x?.[|Invoke()|];
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInFieldInitialization()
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
                private static readonly int Value = Task.Run(() => 1).[|Result|];
            }
            """);
    }

    [Test]
    public async Task ViolationInFieldInitializationInvokingThreadBlockingMethod_SameFileAndType()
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
                private static readonly int Value = [|GetValue()|];

                private static int GetValue()
                {
                    return Task.Run(() => 1).Result;
                }
            }
            """);
    }

    [Test]
    public async Task ViolationInFieldInitializationInvokingThreadBlockingMethod_OtherFileAndType(
        CancellationToken cancellationToken)
    {
        await TestCodeAsync(
            [
                """
                using System;
                using System.Collections.Generic;
                using System.Linq;
                using System.Threading;
                using System.Threading.Tasks;

                namespace Example;

                public class Program
                {
                    private static readonly int Value = OtherClass.[|GetValue()|];
                }
                """,
                """
                using System;
                using System.Collections.Generic;
                using System.Linq;
                using System.Threading;
                using System.Threading.Tasks;

                namespace Example;

                public class OtherClass
                {
                    public static int GetValue()
                    {
                        return Task.Run(() => 1).Result;
                    }
                }
                """,
            ],
            cancellationToken);
    }

    [Test]
    public async Task LockOutsideStaticContext_NoDiagnostics()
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
                public void Process()
                {
                    var @lock = new object();
                    lock (@lock)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task BlockingCallOutsideStaticContext_NoDiagnostics()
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
                public void Process()
                {
                    var result = Task.Run(() => 1).Result;
                    var task = Task.Run(() => 1);
                    task.Wait();
                }
            }
            """);
    }

    [Test]
    public async Task NonBlockingCallInStaticConstructor_NoDiagnostics()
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
                static Program()
                {
                    Console.WriteLine("initialized");
                    var task = Task.Run(() => 1);
                    var text = task.ToString();
                }
            }
            """);
    }

    [Test]
    public async Task UninvokedLocalFunctionInStaticConstructor_NoDiagnostics()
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
                static Program()
                {
                    static void Local()
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.Wait();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task UninvokedLambdaInStaticConstructor_NoDiagnostics()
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
                static Program()
                {
                    Action action = () =>
                    {
                        var sem = new SemaphoreSlim(0, 1);
                        sem.Wait();
                    };
                }
            }
            """);
    }

    [Test]
    public async Task LockAndBlockingCall_ReportsDiagnostics()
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
                static Program()
                {
                    var @lock = new object();
                    [|lock|] (@lock)
                    {
                    }

                    var result = Task.Run(() => 1).[|Result|];
                }
            }
            """);
    }

    [Test]
    public async Task ForeachAndCollectionInitializerInStaticConstructor_NoAnalyzerFailure()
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
                static Program()
                {
                    var values = new List<int> { 1, 2, 3 };
                    foreach (var value in values)
                    {
                        Console.WriteLine(value);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task CollectionInitializerInStaticField_NoAnalyzerFailure()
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
                private static readonly List<int> _values = new() { 1, 2, 3 };
            }
            """);
    }
}

