// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class WithExpressionMemberOrderAnalyzerTests
    : BaseDiagnosticTests<WithExpressionMemberOrderAnalyzer>
{
    [Test]
    public async Task OutOfOrderWithAssignments_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Settings
            {
                public int First { get; init; }
                public int Second { get; init; }
                public int Third { get; init; }
            }

            public class Program
            {
                public void Process(Settings settings)
                {
                    var updated = settings with
                    {
                        Third = 3,
                        [|First = 1|],
                    };
                }
            }
            """);
    }

    [Test]
    public async Task OrderedWithAssignments_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Settings
            {
                public int First { get; init; }
                public int Second { get; init; }
                public int Third { get; init; }
            }

            public class Program
            {
                public void Process(Settings settings)
                {
                    var updated = settings with
                    {
                        First = 1,
                        Third = 3,
                    };
                }
            }
            """);
    }

    [Test]
    public async Task RecordStructWithAssignments_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record struct Settings
            {
                public int First { get; init; }
                public int Second { get; init; }
            }

            public class Program
            {
                public void Process(Settings settings)
                {
                    var updated = settings with
                    {
                        Second = 2,
                        [|First = 1|],
                    };
                }
            }
            """);
    }

    [Test]
    public async Task SingleAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Settings
            {
                public int First { get; init; }
                public int Second { get; init; }
            }

            public class Program
            {
                public void Process(Settings settings)
                {
                    var updated = settings with
                    {
                        Second = 2,
                    };
                }
            }
            """);
    }

    [Test]
    public async Task NestedRecord_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Outer
            {
                public record Settings
                {
                    public int First { get; init; }
                    public int Second { get; init; }
                }
            }

            public class Program
            {
                public void Process(Outer.Settings settings)
                {
                    var updated = settings with
                    {
                        Second = 2,
                        [|First = 1|],
                    };
                }
            }
            """);
    }

    [Test]
    public async Task TwoWithExpressions_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Settings
            {
                public int First { get; init; }
                public int Second { get; init; }
            }

            public class Program
            {
                public void Process(Settings first, Settings second)
                {
                    var firstUpdated = first with
                    {
                        Second = 2,
                        [|First = 1|],
                    };

                    var secondUpdated = second with
                    {
                        Second = 4,
                        [|First = 3|],
                    };
                }
            }
            """);
    }
    [Test]
    public async Task EmptyWithExpression_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Settings
            {
                public int First { get; init; }
            }

            public class Program
            {
                public void Process(Settings settings)
                {
                    var updated = settings with
                    {
                    };
                }
            }
            """);
    }

    [Test]
    public async Task FieldAssignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Settings
            {
                public int First;
                public int Second;
            }

            public class Program
            {
                public void Process(Settings settings)
                {
                    var updated = settings with
                    {
                        Second = 2,
                        [|First = 1|],
                    };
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

            public record BaseSettings
            {
                public int First { get; init; }
            }

            public record Settings : BaseSettings
            {
                public int Second { get; init; }
            }

            public class Program
            {
                public void Process(Settings settings)
                {
                    var updated = settings with
                    {
                        First = 1,
                        Second = 2,
                    };
                }
            }
            """);
    }
}

