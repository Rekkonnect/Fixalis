// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ComplexWhileConditionAnalyzerTests
    : BaseDiagnosticTests<ComplexWhileConditionAnalyzer>
{
    [Test]
    public async Task SimpleComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(int index, int count)
                {
                    while (index < count)
                    {
                        index++;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Invocation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public bool IsReady() => true;

                public void Run()
                {
                    [|while|] (IsReady())
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LogicalChain_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool a, bool b, bool c)
                {
                    [|while|] (a && b && c)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task SingleLogicalOperator_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool a, bool b)
                {
                    while (a && b)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConditionalAccess_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Service
            {
                public bool Ready { get; set; }
            }

            public class Program
            {
                public void Run(Service? service)
                {
                    [|while|] (service?.Ready == true)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Assignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public string? Read() => null;

                public void Run()
                {
                    string? line;
                    [|while|] ((line = Read()) is not null)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Ternary_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool flag, bool a, bool b)
                {
                    [|while|] (flag ? a : b)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task DoWhileCondition_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public bool IsReady() => true;

                public void Run()
                {
                    do
                    {
                    }
                    while (IsReady());
                }
            }
            """);
    }

    [Test]
    public async Task MultipleWhileLoops_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public bool IsReady() => true;

                public void Run()
                {
                    [|while|] (IsReady())
                    {
                    }

                    [|while|] (IsReady() && IsReady() && IsReady())
                    {
                    }
                }
            }
            """);
    }
}

