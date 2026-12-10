// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ThrowInFinallyAnalyzerTests
    : BaseDiagnosticTests<ThrowInFinallyAnalyzer>
{
    [Test]
    public async Task ThrowInFinally_ReportsDiagnostic()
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
                    finally
                    {
                        [|throw new InvalidOperationException("cleanup failed");|];
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task ThrowInTry_NoDiagnostics()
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
                        throw new InvalidOperationException();
                    }
                    finally
                    {
                        Console.WriteLine("cleanup");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ThrowInCatch_NoDiagnostics()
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
                    finally
                    {
                        Console.WriteLine("cleanup");
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task NoThrow_NoDiagnostics()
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
                        Console.WriteLine("work");
                    }
                    finally
                    {
                        Console.WriteLine("cleanup");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ThrowInNestedFinally_ReportsDiagnostic()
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
                        try
                        {
                            ThrowSomething();
                        }
                        finally
                        {
                            [|throw new InvalidOperationException("inner cleanup failed");|];
                        }
                    }
                    finally
                    {
                        Console.WriteLine("outer cleanup");
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task ThrowInFinallyInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    void Cleanup()
                    {
                        try
                        {
                            ThrowSomething();
                        }
                        finally
                        {
                            [|throw new InvalidOperationException("cleanup failed");|];
                        }
                    }

                    Cleanup();
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }

    [Test]
    public async Task MultipleThrowsInFinally_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    try
                    {
                        ThrowSomething();
                    }
                    finally
                    {
                        if (value < 0)
                        {
                            [|throw new InvalidOperationException("negative cleanup");|];
                        }

                        if (value > 10)
                        {
                            [|throw new InvalidOperationException("large cleanup");|];
                        }
                    }
                }

                private static void ThrowSomething()
                    => throw new InvalidOperationException();
            }
            """);
    }
}

