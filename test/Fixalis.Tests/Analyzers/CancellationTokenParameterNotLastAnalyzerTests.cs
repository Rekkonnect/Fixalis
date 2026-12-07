// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CancellationTokenParameterNotLastAnalyzerTests
    : BaseDiagnosticTests<CancellationTokenParameterNotLastAnalyzer>
{
    [Test]
    public async Task CancellationTokenLast_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(int value, CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task CancellationTokenFirst_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void [|Process|](CancellationToken cancellationToken, int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task CancellationTokenOnly_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task CancellationTokenFollowedByParams_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken, params int[] values)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NonCancellationTokenMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(int value, string text)
                {
                }
            }
            """);
    }

    [Test]
    public async Task CancellationTokenFollowedByRegularParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void [|Process|](int value, CancellationToken cancellationToken, string text)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public interface IWorker
            {
                void [|Process|](CancellationToken cancellationToken, int value);
            }
            """);
    }

    [Test]
    public async Task Override_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public abstract class WorkerBase
            {
                public abstract void [|Process|](CancellationToken cancellationToken, int value);
            }

            public class Worker : WorkerBase
            {
                public override void [|Process|](CancellationToken cancellationToken, int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task Constructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Worker
            {
                public [|Worker|](CancellationToken cancellationToken, int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task LocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    void [|Local|](CancellationToken cancellationToken, int value)
                    {
                    }

                    Local(default, 0);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleViolations_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void [|First|](CancellationToken cancellationToken, int value)
                {
                }

                public void [|Second|](int value, CancellationToken cancellationToken, string text)
                {
                }
            }
            """);
    }
}

