// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AwaitBeforeDisposeAnalyzerTests
    : BaseDiagnosticTests<AwaitBeforeDisposeAnalyzer>
{
    [Test]
    public async Task UsingStatement_TaskNotAwaited_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        var task = [|resource.WorkAsync()|];
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task UsingDeclaration_TaskNotAwaited_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using var resource = new Resource();
                    var task = [|resource.WorkAsync()|];
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task TaskTypedLocalFromGenericTask_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        Task task = [|resource.WorkWithResultAsync()|];
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task<string> WorkWithResultAsync() => Task.FromResult("done");
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task AwaitedTask_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task ProcessAsync()
                {
                    using (var resource = new Resource())
                    {
                        var task = resource.WorkAsync();
                        await task;
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task ReturnedTask_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task Process()
                {
                    using (var resource = new Resource())
                    {
                        var task = resource.WorkAsync();
                        return task;
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task NonTaskExpression_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        int pending;
                        var value = resource.Work();
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public int Work() => 0;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task TaskOutsideUsing_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(Resource resource)
                {
                    var task = resource.WorkAsync();
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task DiscardedTask_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        _ = resource.WorkAsync();
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task DiscardedDeclaration_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        var _ = resource.WorkAsync();
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task TaskAssignedToProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private Task? Pending { get; set; }

                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        var task = resource.WorkAsync();
                        Pending = task;
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task TaskCopiedFromExistingTask_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(Task existing)
                {
                    using (var resource = new Resource())
                    {
                        var task = existing;
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task TaskInsideLocalFunction_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        void Run()
                        {
                            var task = resource.WorkAsync();
                        }

                        Run();
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task TaskInsideLambda_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var resource = new Resource())
                    {
                        Action run = () =>
                        {
                            var task = resource.WorkAsync();
                        };

                        run();
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task TaskInNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Outer
            {
                public sealed class Inner
                {
                    public void Process()
                    {
                        using (var resource = new Resource())
                        {
                            var task = [|resource.WorkAsync()|];
                        }
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }

    [Test]
    public async Task MultipleTasksNotAwaited_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    using (var first = new Resource())
                    {
                        var task1 = [|first.WorkAsync()|];
                        var task2 = [|first.WorkAsync()|];
                    }

                    using (var second = new Resource())
                    {
                        var task3 = [|second.WorkAsync()|];
                    }
                }
            }

            public sealed class Resource : IDisposable
            {
                public Task WorkAsync() => Task.CompletedTask;
                public void Dispose() { }
            }
            """);
    }
}

