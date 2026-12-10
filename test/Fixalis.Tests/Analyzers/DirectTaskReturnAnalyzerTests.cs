// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DirectTaskReturnAnalyzerTests
    : BaseDiagnosticTests<DirectTaskReturnAnalyzer>
{
    [Test]
    public async Task DirectInvocationReturn_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Process()
                {
                    return [|GetAsync()|];
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task StaticInvocationReturn_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Process()
                {
                    return [|Task.Delay(1)|];
                }
            }
            """);
    }

    [Test]
    public async Task CastInvocationReturn_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Process()
                {
                    return [|(Task)GetAsync()|];
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Process() => [|GetAsync()|];

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task ExplicitInterfaceImplementation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public interface IWorker
            {
                Task Process();
            }

            public sealed class Program : IWorker
            {
                Task IWorker.Process()
                {
                    return [|GetAsync()|];
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task AwaitedReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> ProcessAsync()
                {
                    return await GetValueAsync();
                }

                private async Task<int> GetValueAsync()
                {
                    await Task.Yield();
                    return 1;
                }
            }
            """);
    }

    [Test]
    public async Task FieldReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private readonly Task _pending = Task.CompletedTask;

                public Task Process()
                {
                    return _pending;
                }
            }
            """);
    }

    [Test]
    public async Task ArrayElementReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private readonly Task[] _pending = new Task[1];

                public Task Process()
                {
                    return _pending[0];
                }
            }
            """);
    }

    [Test]
    public async Task PropertyReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Pending => Task.CompletedTask;

                public Task Process()
                {
                    return Pending;
                }
            }
            """);
    }

    [Test]
    public async Task TaskCompletedTaskReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Process()
                {
                    return Task.CompletedTask;
                }
            }
            """);
    }

    [Test]
    public async Task NonTaskReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Count()
                {
                    return GetCount();
                }

                private int GetCount() => 1;
            }
            """);
    }

    [Test]
    public async Task VoidReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    return;
                }
            }
            """);
    }

    [Test]
    public async Task PropertyGetterReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Pending
                {
                    get
                    {
                        return GetAsync();
                    }
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task LambdaReturn_NoDiagnostics()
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
                    Func<Task> operation = () =>
                    {
                        return GetAsync();
                    };

                    _ = operation;
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task LocalFunctionReturn_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Task Local()
                    {
                        return [|GetAsync()|];
                    }

                    _ = Local();
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task NestedTypeMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Outer
            {
                public sealed class Inner
                {
                    public Task Process()
                    {
                        return [|GetAsync()|];
                    }

                    private Task GetAsync() => Task.CompletedTask;
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDirectInvocationReturns_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task First()
                {
                    return [|GetAsync()|];
                }

                public Task Second()
                {
                    return [|GetAsync()|];
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }
}

