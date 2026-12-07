// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnobservedTaskAnalyzerTests
    : BaseDiagnosticTests<UnobservedTaskAnalyzer>
{
    [Test]
    public async Task TaskStatement_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|Task.Delay(1000)|];
                }
            }
            """);
    }

    [Test]
    public async Task TaskReturningMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|DoWorkAsync()|];
                }

                public async Task DoWorkAsync()
                {
                    await Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task Await_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Process()
                {
                    await Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task CustomTaskLikeMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    _ = DoWork();
                }

                public Task DoWork()
                {
                    return Task.CompletedTask;
                }
            }
            """);
    }

    [Test]
    public async Task CustomTaskType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    DoWork();
                }

                public CustomTask DoWork()
                {
                    return new CustomTask();
                }
            }

            public class CustomTask
            {
            }
            """);
    }

    [Test]
    public async Task Assignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Task task = Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task DiscardAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    _ = Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task ReturnTask_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Process()
                {
                    return Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task NonTaskMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    DoWork();
                }

                public void DoWork()
                {
                }
            }
            """);
    }

    [Test]
    public async Task TaskOfT_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|Task.FromResult(42)|];
                }
            }
            """);
    }

    [Test]
    public async Task TaskOfT_Assignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Task<int> task = Task.FromResult(42);
                }
            }
            """);
    }

    [Test]
    public async Task ValueTaskMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|GetValueTask()|];
                }

                public ValueTask<int> GetValueTask()
                {
                    return new ValueTask<int>(42);
                }
            }
            """);
    }

    [Test]
    public async Task TaskInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Action Process()
                {
                    return () =>
                    {
                        [|Task.Delay(1000)|];
                    };
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnobservedTasks_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|Task.Delay(1000)|];
                    [|Task.Delay(2000)|];
                }
            }
            """);
    }

    [Test]
    public async Task TaskReturningCustomMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|ComputeAsync()|];
                }

                public Task<int> ComputeAsync()
                {
                    return Task.FromResult(42);
                }
            }
            """);
    }

    [Test]
    public async Task TaskReturningCustomMethod_Discard_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    _ = ComputeAsync();
                }

                public Task<int> ComputeAsync()
                {
                    return Task.FromResult(42);
                }
            }
            """);
    }
}

