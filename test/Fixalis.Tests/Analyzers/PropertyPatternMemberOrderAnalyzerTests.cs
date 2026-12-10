// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class PropertyPatternMemberOrderAnalyzerTests
    : BaseDiagnosticTests<PropertyPatternMemberOrderAnalyzer>
{
    [Test]
    public async Task OutOfOrderPropertyPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    return settings is { Second: 2, [|First: 1|] };
                }
            }
            """);
    }

    [Test]
    public async Task OrderedPropertyPattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    return settings is { First: 1, Second: 2 };
                }
            }
            """);
    }

    [Test]
    public async Task SwitchExpressionPropertyPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public string Process(Settings settings)
                {
                    return settings switch
                    {
                        { Second: 2, [|First: 1|] } => "matched",
                        _ => "other",
                    };
                }
            }
            """);
    }

    [Test]
    public async Task SingleSubpattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    return settings is { Second: 2 };
                }
            }
            """);
    }

    [Test]
    public async Task NestedTypePattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Outer
            {
                public class Settings
                {
                    public int First { get; set; }
                    public int Second { get; set; }
                }
            }

            public class Program
            {
                public bool Process(Outer.Settings settings)
                {
                    return settings is { Second: 2, [|First: 1|] };
                }
            }
            """);
    }

    [Test]
    public async Task TwoPatterns_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings first, Settings second)
                {
                    return first is { Second: 2, [|First: 1|] }
                        && second is { Second: 4, [|First: 3|] };
                }
            }
            """);
    }
    [Test]
    public async Task EmptyPropertyPattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    return settings is { };
                }
            }
            """);
    }

    [Test]
    public async Task UnconstrainedTypeParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process<T>(T value)
                {
                    return value is { };
                }
            }
            """);
    }

    [Test]
    public async Task ExtendedPropertyPattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public Inner Nested { get; set; } = new();
            }

            public class Inner
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    return settings is { Nested.Second: 2 };
                }
            }
            """);
    }

    [Test]
    public async Task InheritedMember_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class BaseSettings
            {
                public int First { get; set; }
            }

            public class Settings : BaseSettings
            {
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    return settings is { First: 1, Second: 2 };
                }
            }
            """);
    }

    [Test]
    public async Task SwitchStatementPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    switch (settings)
                    {
                        case { Second: 2, [|First: 1|] }:
                            return true;
                        default:
                            return false;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NestedPropertyPattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public Inner Nested { get; set; } = new();
            }

            public class Inner
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public bool Process(Settings settings)
                {
                    return settings is { Nested: { First: 1, Second: 2 } };
                }
            }
            """);
    }
}

