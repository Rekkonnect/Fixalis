// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class NoDoWhileAnalyzerTests
    : BaseDiagnosticTests<NoDoWhileAnalyzer>
{
    [Test]
    public async Task DoWhile_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    [|do|]
                    {
                    }
                    while (condition);
                }
            }
            """);
    }

    [Test]
    public async Task While_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    while (condition)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task For_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    for (int i = 0; i < 3; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NoLoop_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    if (condition)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NestedDoWhile_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    [|do|]
                    {
                        [|do|]
                        {
                        }
                        while (condition);
                    }
                    while (condition);
                }
            }
            """);
    }

    [Test]
    public async Task DoWhileInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void Local()
                    {
                        [|do|]
                        {
                        }
                        while (condition);
                    }

                    Local();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDoWhileLoops_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    [|do|] { } while (condition);
                    [|do|] { } while (condition);
                }
            }
            """);
    }
}

