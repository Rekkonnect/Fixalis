// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RethrowLosesStackTraceAnalyzerTests
    : BaseDiagnosticTests<RethrowLosesStackTraceAnalyzer>
{
    [Test]
    public async Task ThrowExceptionInCatch_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    try
                    {
                        ThrowSomething();
                    }
                    catch (Exception ex)
                    {
                        [|throw ex;|]
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task ThrowSemicolonInCatch_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    try
                    {
                        ThrowSomething();
                    }
                    catch (Exception)
                    {
                        throw;
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task ThrowNewInCatch_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    try
                    {
                        ThrowSomething();
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException("wrapped", ex);
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task ThrowExceptionOutsideCatch_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(Exception ex)
                {
                    throw ex;
                }
            }
            """);
    }

    [Test]
    public async Task ThrowExceptionInNestedCatch_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    try
                    {
                        ThrowSomething();
                    }
                    catch (Exception ex)
                    {
                        try
                        {
                            ThrowSomething();
                        }
                        catch (Exception inner)
                        {
                            [|throw inner;|]
                        }
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task ThrowExceptionInCatchFilter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    try
                    {
                        ThrowSomething();
                    }
                    catch (Exception ex) when (ex is not null)
                    {
                        [|throw ex;|]
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task ThrowExceptionInLocalFunctionInsideCatch_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    try
                    {
                        ThrowSomething();
                    }
                    catch (Exception ex)
                    {
                        void Rethrow()
                        {
                            [|throw ex;|]
                        }

                        Rethrow();
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task MultipleRethrows_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if (value < 0)
                    {
                        try
                        {
                            ThrowSomething();
                        }
                        catch (Exception ex)
                        {
                            [|throw ex;|]
                        }
                    }

                    if (value > 10)
                    {
                        try
                        {
                            ThrowSomething();
                        }
                        catch (Exception ex)
                        {
                            [|throw ex;|]
                        }
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }
}

