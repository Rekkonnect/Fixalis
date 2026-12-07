// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnintendedEnumPatternMatchingAnalyzerTests
    : BaseDiagnosticTests<UnintendedEnumPatternMatchingAnalyzer>
{
    [Test]
    public async Task EnumPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|Enum|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task DelegatePattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|Delegate|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ArrayPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|Array|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MulticastDelegatePattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|MulticastDelegate|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ValueTypePattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|ValueType|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ObjectPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|Object|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TypePattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|Type|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task StringPattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is string)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task SwitchArmPredefinedTypePattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Check(object value)
                {
                    return value switch
                    {
                        string => 1,
                        int => 2,
                        _ => 0,
                    };
                }
            }
            """);
    }

    [Test]
    public async Task CustomEnumPattern_NoDiagnostics()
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
                public void Check(object value)
                {
                    if (value is Color)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ShadowedEnumType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using Other;

            namespace Other
            {
                public class Enum
                {
                }
            }

            namespace Example
            {
                public class Program
                {
                    public void Check(object value)
                    {
                        if (value is Enum)
                        {
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task AliasedEnumType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using MyEnum = System.Enum;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is MyEnum)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task QualifiedEnumType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is System.Enum)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task PredefinedObjectPattern_NoDiagnostics()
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

    [Test]
    public async Task PatternInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Outer(object value)
                {
                    void Local(object nested)
                    {
                        if (nested is [|Delegate|])
                        {
                        }
                    }

                    Local(value);
                }
            }
            """);
    }

    [Test]
    public async Task MultiplePatterns_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is [|Enum|])
                    {
                    }

                    if (value is [|Delegate|])
                    {
                    }

                    if (value is [|Array|])
                    {
                    }
                }
            }
            """);
    }
}

