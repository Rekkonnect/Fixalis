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
                public Task [|ProcessAsync|]() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task MethodShouldAccept_GenericTaskReturningMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task<int> [|ComputeAsync|]() => Task.FromResult(1);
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
                    public Task<int> [|LoadAsync|]() => Task.FromResult(1);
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
                public virtual Task [|WorkAsync|]() => Task.CompletedTask;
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
                public Task [|FirstAsync|]() => Task.CompletedTask;

                public Task<int> [|SecondAsync|]() => Task.FromResult(1);
            }
            """);
    }
}

