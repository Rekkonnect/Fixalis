// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ValueTaskConsumptionAnalyzerTests
    : BaseDiagnosticTests<ValueTaskConsumptionAnalyzer>
{
    [Test]
    public async Task Field_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private ValueTask [|_pending|];
            }
            """);
    }

    [Test]
    public async Task AutoProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask [|Pending|] { get; set; }
            }
            """);
    }

    [Test]
    public async Task PositionalRecordProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public record Holder(ValueTask [|Pending|]);
            """);
    }

    [Test]
    public async Task DoubleAwait_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    ValueTask task = GetAsync();
                    await task;
                    await [|task|];
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task DoubleGetAwaiter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    ValueTask task = GetAsync();
                    task.GetAwaiter();
                    [|task|].GetAwaiter();
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task SingleAwait_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    ValueTask task = GetAsync();
                    await task;
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task PassThroughReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask ForwardParameter(ValueTask value)
                {
                    return value;
                }

                public ValueTask ForwardLocal()
                {
                    ValueTask task = GetAsync();
                    return task;
                }

                public ValueTask ForwardInvocation()
                {
                    return GetAsync();
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task ReturnConsumedLocal_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask<int> Run()
                {
                    ValueTask<int> task = GetAsync();
                    _ = task.Result;
                    return [|task|];
                }

                private ValueTask<int> GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task ReturnConsumedParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask<int> Run(ValueTask<int> value)
                {
                    _ = value.Result;
                    return ([|value|]);
                }
            }
            """);
    }

    [Test]
    public async Task DoubleAwaitInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    async Task LocalAsync()
                    {
                        ValueTask task = GetAsync();
                        await task;
                        await [|task|];
                    }

                    _ = LocalAsync();
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task NonValueTaskField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private readonly Task _pending = Task.CompletedTask;

                private int Count => 0;
            }
            """);
    }

    [Test]
    public async Task TaskLocalAwaitedTwice_NoDiagnostics()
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
                    await task;
                    await task;
                }

                private Task GetAsync() => Task.CompletedTask;
            }
            """);
    }

    [Test]
    public async Task SameNameInSiblingScopes_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    {
                        ValueTask task = GetAsync();
                        await task;
                    }

                    {
                        ValueTask task = GetAsync();
                        await task;
                    }
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task ConsumedThenPassedAsArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    ValueTask<int> task = GetAsync();
                    _ = task.Result;
                    Sink(task);
                }

                private static void Sink(ValueTask<int> value)
                {
                }

                private ValueTask<int> GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task ValueTaskMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public ValueTask Create()
                {
                    return GetAsync();
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task AbstractValueTaskMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public abstract class Program
            {
                public abstract ValueTask RunAsync();
            }
            """);
    }

    [Test]
    public async Task MultipleValueTaskHazards_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private ValueTask<int> [|_stored|];

                public async Task DoubleAwaitAsync()
                {
                    ValueTask<int> task = GetAsync();
                    await task;
                    await [|task|];
                }

                public ValueTask<int> ConsumeAndReturn()
                {
                    ValueTask<int> task = GetAsync();
                    _ = task.Result;
                    return [|task|];
                }

                private ValueTask<int> GetAsync() => default;
            }
            """);
    }
}

