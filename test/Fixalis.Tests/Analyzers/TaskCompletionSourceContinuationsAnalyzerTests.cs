// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class TaskCompletionSourceContinuationsAnalyzerTests
    : BaseDiagnosticTests<TaskCompletionSourceContinuationsAnalyzer>
{
    [Test]
    public async Task TaskCompletionSourceWithoutOptions_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public TaskCompletionSource Create()
                {
                    return [|new TaskCompletionSource()|];
                }
            }
            """);
    }

    [Test]
    public async Task TaskCompletionSourceOfTWithoutOptions_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public TaskCompletionSource<int> Create()
                {
                    return [|new TaskCompletionSource<int>()|];
                }
            }
            """);
    }

    [Test]
    public async Task TaskCompletionSourceWithRunContinuationsAsynchronously_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public TaskCompletionSource Create()
                {
                    return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                }
            }
            """);
    }

    [Test]
    public async Task TaskCompletionSourceOfTWithRunContinuationsAsynchronously_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public TaskCompletionSource<int> Create()
                {
                    return new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                }
            }
            """);
    }

    [Test]
    public async Task TaskCompletionSourceWithOtherOptions_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public TaskCompletionSource Create()
                {
                    return [|new TaskCompletionSource(TaskCreationOptions.DenyChildAttach)|];
                }
            }
            """);
    }

    [Test]
    public async Task TaskCompletionSourceOfTWithOtherOptions_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public TaskCompletionSource<int> Create()
                {
                    return [|new TaskCompletionSource<int>(TaskCreationOptions.DenyChildAttach)|];
                }
            }
            """);
    }

    [Test]
    public async Task TaskCompletionSourceWithObjectState_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public TaskCompletionSource Create()
                {
                    return [|new TaskCompletionSource(new object())|];
                }
            }
            """);
    }

    [Test]
    public async Task MultipleTaskCompletionSources_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Create()
                {
                    TaskCompletionSource first = [|new TaskCompletionSource()|];
                    TaskCompletionSource<int> second = [|new TaskCompletionSource<int>()|];
                    _ = first;
                    _ = second;
                }
            }
            """);
    }
}

