// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AwaitCompletedTaskAnalyzerTests
    : BaseDiagnosticTests<AwaitCompletedTaskAnalyzer>
{
    [Test]
    public async Task CompletedTask_Reports()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await [|Task.CompletedTask|];
                }
            }
            """);
    }

    [Test]
    public async Task FromResultWithConfigureAwait_Reports()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> RunAsync()
                {
                    var value = await [|Task.FromResult(42)|].ConfigureAwait(false);
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task RealAwait_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task FromResultWithoutAwait_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public Task<int> RunAsync()
                {
                    var pending = Task.FromResult(42);
                    return pending;
                }
            }
            """);
    }

    [Test]
    public async Task ShadowedCompletedTask_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public static Task CompletedTask => Task.Delay(1);

                public async Task RunAsync()
                {
                    await CompletedTask;
                }
            }
            """);
    }

    [Test]
    public async Task TaskYield_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await Task.Yield();
                }
            }
            """);
    }

    [Test]
    public async Task TwoCompletedAwaits_ReportEach()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await [|Task.CompletedTask|];
                    var value = await [|Task.FromResult(1)|];
                }
            }
            """);
    }
}

