// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class MethodShouldAcceptCancellationTokenAnalyzerTests
    : BaseDiagnosticTests<MethodShouldAcceptCancellationTokenAnalyzer>
{
    [Test]
    public async Task MethodShouldAccept_TaskReturningMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task [|ProcessAsync|]() => Task.Delay(1);
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_GenericTaskReturningMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task<int> [|ComputeAsync|]() => LoadAsync(CancellationToken.None);

                private Task<int> LoadAsync(CancellationToken token) => Task.FromResult(1);
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_NestedTypeMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public Task<int> [|LoadAsync|]() => Task.Delay(1).ContinueWith(_ => 1);
                }
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_ValueTaskReturningMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask ProcessAsync() => default;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_VoidMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                }
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_IntReturningMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Count() => 0;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_ArrayReturningMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int[] GetValues() => new int[0];
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_ExistingCancellationToken_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task ProcessAsync(CancellationToken token) => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_AsyncMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task ProcessAsync() => await Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_OverrideMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class BaseWorker
            {
                public virtual Task [|WorkAsync|]() => Task.Delay(1);
            }

            public class Worker : BaseWorker
            {
                public override Task WorkAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_InterfaceImplementation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public interface IWorker
            {
                Task [|WorkAsync|]();
            }

            public class Worker : IWorker
            {
                public Task WorkAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_ExplicitInterfaceImplementation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public interface IWorker
            {
                Task [|RunAsync|]();
            }

            public class Worker : IWorker
            {
                Task IWorker.RunAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_MultipleTaskMethods_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task [|FirstAsync|]() => Task.Delay(1);

                public Task<int> [|SecondAsync|]() => Task.Delay(2).ContinueWith(_ => 1);
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_TaskCompletedTask_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task ProcessAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_TaskFromResult_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task<int> ComputeAsync() => Task.FromResult(1);
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_AsyncMethodWithCancelableOperation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task [|ProcessAsync|]()
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_AsyncMethodWithCompletedResult_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> ComputeAsync()
                {
                    return await Task.FromResult(1);
                }
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_TaskWhenAll_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task [|WhenAllAsync|]() => Task.WhenAll(Task.CompletedTask);
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_AbstractMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public abstract class Worker
            {
                public abstract Task [|WorkAsync|]();
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_ValueTaskWithCancelableOperation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask [|ProcessAsync|]() => new ValueTask(Task.Delay(1));
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_LocalFunctionTaskReturning_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Task [|LoadAsync|]() => Task.Delay(1);
                    LoadAsync();
                }
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_LocalFunctionCompletedTask_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Task LoadAsync() => Task.CompletedTask;
                    LoadAsync();
                }
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_CancelableConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Worker
            {
                public Worker(CancellationToken token)
                {
                }
            }

            public class Program
            {
                public Task [|CreateAsync|]()
                    => Task.FromResult(new Worker(CancellationToken.None));
            }
            """);
    }
}

