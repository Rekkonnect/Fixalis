// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnintendedEnumPatternMatchingAnalyzerTests
    : BaseDiagnosticTests<UnintendedEnumPatternMatchingAnalyzer>
{
    [Test]
    public async Task EnumValueIsEnum_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
                Green,
            }

            public class Program
            {
                public void Check(Color value)
                {
                    if (value is [|Enum|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task EnumValueIsQualifiedEnum_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color value)
                {
                    if (value is [|System.Enum|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableEnumValueIsEnum_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color? value)
                {
                    if (value is [|Enum|])
                    {
                    }
                }
            }
            """);
    }


    [Test]
    public async Task ObjectValueIsEnum_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is Enum)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task EnumValueIsConcreteEnum_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color value)
                {
                    if (value is Color)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task StringValueIsEnum_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if (value is Enum)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleEnumChecks_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color first, Color second)
                {
                    if (first is [|Enum|])
                    {
                    }

                    if (second is [|Enum|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ObjectValueIsObject_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is object)
                    {
                    }
                }
            }
            """);
    }
}

