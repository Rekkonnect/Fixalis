// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class SwitchCasesNotInEnumOrderAnalyzerTests
    : BaseDiagnosticTests<SwitchCasesNotInEnumOrderAnalyzer>
{
    [Test]
    public async Task SwitchStatementOutOfOrder_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
                Wednesday,
            }

            public class Program
            {
                public void Handle(Day day)
                {
                    switch (day)
                    {
                        case Day.Tuesday:
                            break;
                        [|case Day.Monday:|]
                            break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task SwitchExpressionOutOfOrder_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
                Wednesday,
            }

            public class Program
            {
                public string Describe(Day day)
                {
                    return day switch
                    {
                        Day.Tuesday => "tuesday",
                        [|Day.Monday => "monday"|],
                        _ => "other",
                    };
                }
            }
            """);
    }

    [Test]
    public async Task SwitchStatementInOrder_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
                Wednesday,
            }

            public class Program
            {
                public void Handle(Day day)
                {
                    switch (day)
                    {
                        case Day.Monday:
                            break;
                        default:
                            break;
                        case Day.Tuesday:
                            break;
                        case Day.Wednesday:
                            break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task SwitchExpressionInOrder_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
                Wednesday,
            }

            public class Program
            {
                public string Describe(Day day)
                {
                    return day switch
                    {
                        Day.Monday => "monday",
                        Day.Tuesday => "tuesday",
                        _ => "other",
                    };
                }
            }
            """);
    }

    [Test]
    public async Task NonEnumGoverningExpression_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(int value)
                {
                    switch (value)
                    {
                        case 2:
                            break;
                        case 1:
                            break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task EmptySwitch_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
            }

            public class Program
            {
                public void Handle(Day day)
                {
                    switch (day)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task UnknownConstantName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
            }

            public static class Aliases
            {
                public const Day First = Day.Monday;
            }

            public class Program
            {
                public void Handle(Day day)
                {
                    switch (day)
                    {
                        case Aliases.First:
                            break;
                        case Day.Tuesday:
                            break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task FlagsEnum_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [Flags]
            public enum Permissions
            {
                None = 0,
                Read = 1,
                Write = 2,
            }

            public class Program
            {
                public void Handle(Permissions permissions)
                {
                    switch (permissions)
                    {
                        case Permissions.Write:
                            break;
                        case Permissions.Read:
                            break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task FlagsEnumSwitchExpression_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [Flags]
            public enum Permissions
            {
                None = 0,
                Read = 1,
                Write = 2,
            }

            public class Program
            {
                public string Describe(Permissions permissions)
                {
                    return permissions switch
                    {
                        Permissions.Write => "write",
                        Permissions.Read => "read",
                        _ => "none",
                    };
                }
            }
            """);
    }

    [Test]
    public async Task SwitchInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
                Wednesday,
            }

            public class Program
            {
                public void Outer(Day day)
                {
                    void Local(Day value)
                    {
                        switch (value)
                        {
                            case Day.Wednesday:
                                break;
                            [|case Day.Tuesday:|]
                                break;
                        }
                    }

                    Local(day);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleSwitches_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Day
            {
                Monday,
                Tuesday,
                Wednesday,
                Thursday,
                Friday,
            }

            public class Program
            {
                public void Handle(Day day)
                {
                    switch (day)
                    {
                        case Day.Tuesday:
                            break;
                        [|case Day.Monday:|]
                            break;
                    }

                    switch (day)
                    {
                        case Day.Friday:
                            break;
                        [|case Day.Thursday:|]
                            break;
                    }
                }
            }
            """);
    }
}

