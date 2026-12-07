// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CancellationTokenNotPassedAnalyzerEpic10Tests
    : BaseDiagnosticTests<CancellationTokenNotPassedAnalyzerEpic10>
{
    [Test]
    public async Task DefaultLiteralWithCancellationTokenParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    [|SomeOperation(default)|];
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task DefaultExpressionWithCancellationTokenParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    [|SomeOperation(default(CancellationToken))|];
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InstanceFieldCancellationToken_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process()
                {
                    [|SomeOperation(default)|];
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticFieldCancellationToken_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private static readonly CancellationToken CancellationTokenInstance = CancellationToken.None;

                public void Process()
                {
                    [|SomeOperation(default)|];
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task PropertyCancellationToken_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private CancellationToken CurrentCancellationToken => CancellationToken.None;

                public void Process()
                {
                    [|SomeOperation(default)|];
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NonDefaultToken_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation(cancellationToken);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NoAccessibleCancellationToken_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    SomeOperation(default);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodWithInstanceField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation(default);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodWithInstanceProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private CancellationToken CurrentCancellationToken => CancellationToken.None;

                public static void Process()
                {
                    SomeOperation(default);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task DefaultInsidePropertyAccessor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public int Value
                {
                    get
                    {
                        [|SomeOperation(default)|];
                        return 1;
                    }
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDefaultCalls_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process()
                {
                    [|SomeOperation(default)|];
                    [|SomeOperation(default(CancellationToken))|];
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }
}

