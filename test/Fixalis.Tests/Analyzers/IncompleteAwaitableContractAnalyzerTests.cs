// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class IncompleteAwaitableContractAnalyzerTests
    : BaseDiagnosticTests<IncompleteAwaitableContractAnalyzer>
{
    [Test]
    public async Task ValidAwaitable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Awaitable
            {
                public Awaiter GetAwaiter() => new();
            }

            public struct Awaiter : INotifyCompletion
            {
                public bool IsCompleted => true;

                public void OnCompleted(Action continuation)
                {
                }

                public void GetResult()
                {
                }
            }
            """);
    }

    [Test]
    public async Task MissingIsCompleted_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class [|Awaitable|]
            {
                public Awaiter GetAwaiter() => new();
            }

            public struct Awaiter : INotifyCompletion
            {
                public void OnCompleted(Action continuation)
                {
                }

                public void GetResult()
                {
                }
            }
            """);
    }

    [Test]
    public async Task MissingNotifyCompletion_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class [|Awaitable|]
            {
                public Awaiter GetAwaiter() => new();
            }

            public struct Awaiter
            {
                public bool IsCompleted => true;

                public void GetResult()
                {
                }
            }
            """);
    }

    [Test]
    public async Task MissingGetResult_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class [|Awaitable|]
            {
                public Awaiter GetAwaiter() => new();
            }

            public struct Awaiter : INotifyCompletion
            {
                public bool IsCompleted => true;

                public void OnCompleted(Action continuation)
                {
                }
            }
            """);
    }

    [Test]
    public async Task TypeWithoutGetAwaiter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Unrelated
            {
                public bool IsCompleted => true;

                public void GetResult()
                {
                }
            }
            """);
    }

    [Test]
    public async Task TaskAwaiter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;
            using System.Threading.Tasks;

            namespace Example;

            public class Awaitable
            {
                public TaskAwaiter GetAwaiter() => default;
            }
            """);
    }

    [Test]
    public async Task NestedAwaitable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Outer
            {
                public class [|Awaitable|]
                {
                    public Awaiter GetAwaiter() => new();
                }

                public struct Awaiter
                {
                    public bool IsCompleted => true;
                }
            }
            """);
    }

    [Test]
    public async Task TwoAwaitables_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class [|FirstAwaitable|]
            {
                public Awaiter GetAwaiter() => new();
            }

            public class [|SecondAwaitable|]
            {
                public Awaiter GetAwaiter() => new();
            }

            public struct Awaiter
            {
                public bool IsCompleted => true;
            }
            """);
    }
}

