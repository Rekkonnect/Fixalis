// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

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
                private ValueTask {|FXL0119:_pending|};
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
                public ValueTask {|FXL0119:Pending|} { get; set; }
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

            public record Holder(ValueTask {|FXL0119:Pending|});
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
                    await {|FXL0074:task|};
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
                    {|FXL0074:task|}.GetAwaiter();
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
                    return {|FXL0120:task|};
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
                    return ({|FXL0120:value|});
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
                        await {|FXL0074:task|};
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
                private ValueTask<int> {|FXL0119:_stored|};

                public async Task DoubleAwaitAsync()
                {
                    ValueTask<int> task = GetAsync();
                    await task;
                    await {|FXL0074:task|};
                }

                public ValueTask<int> ConsumeAndReturn()
                {
                    ValueTask<int> task = GetAsync();
                    _ = task.Result;
                    return {|FXL0120:task|};
                }

                private ValueTask<int> GetAsync() => default;
            }
            """);
    }

    // The `.Result` read is the first consumption, not a second one; it is
    // reported as a blocking read by FXL0001, not by this analyzer.
    [Test]
    public async Task ResultReadOnly_NoDiagnostic()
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
                }

                private ValueTask<int> GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task ResultReadThenAwait_ReportsFXL0074()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    ValueTask<int> task = GetAsync();
                    _ = task.Result;
                    await {|FXL0074:task|};
                }

                private ValueTask<int> GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task Field_ReportsFXL0119()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0119", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                private ValueTask {|#0:_pending|};
            }
            """);
    }

    [Test]
    public async Task DoubleAwait_ReportsFXL0074()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0074", DiagnosticSeverity.Warning).WithLocation(0));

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
                    await {|#0:task|};
                }

                private ValueTask GetAsync() => default;
            }
            """);
    }

    [Test]
    public async Task ReturnConsumedLocal_ReportsFXL0120()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0120", DiagnosticSeverity.Warning).WithLocation(0));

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
                    return {|#0:task|};
                }

                private ValueTask<int> GetAsync() => default;
            }
            """);
    }
}

