// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class SyncTaskWaitReferenceAnalyzerTests
    : BaseDiagnosticTests<SyncTaskWaitReferenceAnalyzer>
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
                public void WaitDelegate()
                {
                    Action wait = [|Task.Delay(1000).Wait|];
                    wait();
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
                public void WaitDelegate(CancellationToken cancellationToken)
                {
                    Action<CancellationToken> wait = [|Task.Delay(1000).Wait|];
                    wait(cancellationToken);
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
                    Func<int, Task> task = Task.Delay;
                }
            }
            """);
    }

    [Test]
    public async Task AsParameter()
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
                public void Delay()
                {
                    Invoke([|Task.Delay(1000).Wait|]);
                }

                private void Invoke(Action action)
                {
                    action();
                }
            }
            """);
    }

    [Test]
    public async Task AsParameterWithCancellationToken()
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
                public void Delay(CancellationToken cancellationToken)
                {
                    Invoke(
                        [|Task.Delay(1000).Wait|],
                        cancellationToken);
                }

                private void Invoke(
                    Action<CancellationToken> action, CancellationToken token)
                {
                    action(token);
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithTimeoutReference_ReportsDiagnostic()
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
                public void WaitDelegate()
                {
                    Func<int, bool> wait = [|Task.Delay(1000).Wait|];
                    wait(100);
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithTimeSpanReference_ReportsDiagnostic()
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
                public void WaitDelegate()
                {
                    Func<TimeSpan, bool> wait = [|Task.Delay(1000).Wait|];
                    wait(TimeSpan.FromSeconds(1));
                }
            }
            """);
    }

    [Test]
    public async Task TaskWaitAllReference_NoDiagnostics()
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
                public void WaitDelegate()
                {
                    Action<Task[]> waitAll = Task.WaitAll;
                    Func<Task[], int> waitAny = Task.WaitAny;
                    waitAll([Task.Delay(1000)]);
                    waitAny([Task.Delay(1000)]);
                }
            }
            """);
    }

    [Test]
    public async Task CustomWaitReference_NoDiagnostics()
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
                public void WaitDelegate()
                {
                    var waiter = new Waiter();
                    Action wait = waiter.Wait;
                    wait();
                }
            }
            """);
    }

    [Test]
    public async Task ConditionalWaitReferences_ReportsDiagnostics()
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
                public void WaitDelegate(bool first)
                {
                    Action wait = first
                        ? [|Task.Delay(1000).Wait|]
                        : [|Task.Run(() => 1).Wait|];
                    wait();
                }
            }
            """);
    }

    [Test]
    public async Task LambdaReturningWaitReference_ReportsDiagnostic()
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
                public void WaitDelegate()
                {
                    Func<Action> factory = () => [|Task.Delay(1000).Wait|];
                    factory()();
                }
            }
            """);
    }

    [Test]
    public async Task GetResultReferenceInAsyncMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    Task<int> task = GetAsync();
                    Func<int> read = [|task.GetAwaiter().GetResult|];
                    _ = read();
                    await Task.CompletedTask;
                }

                private static Task<int> GetAsync() => Task.FromResult(1);
            }
            """);
    }

    [Test]
    public async Task GetResultReferenceInSyncMethod_NoDiagnostic()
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
                    Task<int> task = GetAsync();
                    Func<int> read = task.GetAwaiter().GetResult;
                    _ = read();
                }

                private static Task<int> GetAsync() => Task.FromResult(1);
            }
            """);
    }
}

