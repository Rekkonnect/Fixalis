// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class StringComparisonMissingAnalyzerTests
    : BaseDiagnosticTests<StringComparisonMissingAnalyzer>
{
    [Test]
    public async Task StringEquals_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|string.Equals(value, "abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task StringEqualsWithComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return string.Equals(value, "abc", StringComparison.Ordinal);
                }
            }
            """);
    }

    [Test]
    public async Task StringEqualsWithComparer_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return StringComparer.OrdinalIgnoreCase.Equals(value, "abc");
                }
            }
            """);
    }

    [Test]
    public async Task StringEqualityOperator_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|value == "abc"|];
                }
            }
            """);
    }

    [Test]
    public async Task StringInequalityOperator_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|value != "abc"|];
                }
            }
            """);
    }

    [Test]
    public async Task StartsWith_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|value.StartsWith("abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task StartsWithWithComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return value.StartsWith("abc", StringComparison.Ordinal);
                }
            }
            """);
    }

    [Test]
    public async Task EndsWith_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|value.EndsWith("abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task IndexOf_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Process(string value)
                {
                    return [|value.IndexOf("abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task IndexOfWithComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Process(string value)
                {
                    return value.IndexOf("abc", StringComparison.Ordinal);
                }
            }
            """);
    }

    [Test]
    public async Task Compare_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Process(string value)
                {
                    return [|string.Compare(value, "abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task CompareWithComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Process(string value)
                {
                    return string.Compare(value, "abc", StringComparison.Ordinal);
                }
            }
            """);
    }

    [Test]
    public async Task NonStringEquality_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value == 42;
                }
            }
            """);
    }

    [Test]
    public async Task NonStringEquals_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value.Equals(42);
                }
            }
            """);
    }

    [Test]
    public async Task StringComparisonOperator_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return value.Equals("abc", StringComparison.OrdinalIgnoreCase);
                }
            }
            """);
    }

    [Test]
    public async Task StringComparisonInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Func<string, bool> Process()
                {
                    return value => [|value.StartsWith("abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task CustomStartsWith_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class CustomString
            {
                public bool StartsWith(string value)
                {
                    return true;
                }
            }

            public class Program
            {
                public bool Process(CustomString value)
                {
                    return value.StartsWith("abc");
                }
            }
            """);
    }

    [Test]
    public async Task AdditiveOperator_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Process(int value)
                {
                    return value + 10;
                }
            }
            """);
    }

    [Test]
    public async Task ObjectEqualsWithStringComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(object value)
                {
                    return value.Equals("abc");
                }
            }
            """);
    }

    [Test]
    public async Task CustomEqualsMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class CustomString
            {
                public bool Equals(string value)
                {
                    return true;
                }
            }

            public class Program
            {
                public bool Process(CustomString value)
                {
                    return value.Equals("abc");
                }
            }
            """);
    }

    [Test]
    public async Task StringEqualsInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(string value)
                {
                    bool Compare() => [|value.Equals("abc")|];
                    Console.WriteLine(Compare());
                }
            }
            """);
    }

    [Test]
    public async Task CustomStringEquals_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class CustomString
            {
                public bool Equals(string value)
                {
                    return true;
                }
            }

            public class Program
            {
                public bool Process(CustomString value)
                {
                    return value.Equals("abc");
                }
            }
            """);
    }

    [Test]
    public async Task MultipleComparisons_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(string value)
                {
                    if ([|value == "abc"|])
                    {
                        Console.WriteLine("equal");
                    }

                    if ([|value.StartsWith("abc")|])
                    {
                        Console.WriteLine("starts");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task InstanceEquals_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|value.Equals("abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task InstanceEqualsWithComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return value.Equals("abc", StringComparison.Ordinal);
                }
            }
            """);
    }
}

