// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ObjectInitializerMemberOrderAnalyzerTests
    : BaseDiagnosticTests<ObjectInitializerMemberOrderAnalyzer>
{
    [Test]
    public async Task OutOfOrderInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
                public int Third { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    var settings = new Settings
                    {
                        Second = 2,
                        [|First = 1|],
                    };
                }
            }
            """);
    }

    [Test]
    public async Task OrderedInitializer_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
                public int Third { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    var settings = new Settings
                    {
                        First = 1,
                        Second = 2,
                        Third = 3,
                    };
                }
            }
            """);
    }

    [Test]
    public async Task PartialOrderedInitializer_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
                public int Third { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    var settings = new Settings
                    {
                        First = 1,
                        Third = 3,
                    };
                }
            }
            """);
    }

    [Test]
    public async Task StructInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public struct Settings
            {
                public int First { get; set; }
                public int Second { get; set; }
            }

            public class Program
            {
                public void Process()
                {
                    var settings = new Settings
                    {
                        Second = 2,
                        [|First = 1|],
                    };
                }
            }
            """);
    }

    [Test]
    public async Task EmptyInitializer_NoDiagnostics()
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
                public void Process()
                {
                    var settings = new Settings
                    {
                    };
                }
            }
            """);
    }

    [Test]
    public async Task NestedTypeInitializer_ReportsDiagnostic()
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
                public void Process()
                {
                    var settings = new Outer.Settings
                    {
                        Second = 2,
                        [|First = 1|],
                    };
                }
            }
            """);
    }

    [Test]
    public async Task TwoInitializers_ReportDiagnostics()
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
                public void Process()
                {
                    var first = new Settings
                    {
                        Second = 2,
                        [|First = 1|],
                    };

                    var second = new Settings
                    {
                        Second = 4,
                        [|First = 3|],
                    };
                }
            }
            """);
    }

    [Test]
    public async Task NoInitializer_NoDiagnostics()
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
                public void Process()
                {
                    var settings = new Settings();
                }
            }
            """);
    }

    [Test]
    public async Task FieldInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Settings
            {
                public int First;
                public int Second;
            }

            public class Program
            {
                public void Process()
                {
                    var settings = new Settings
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
                public void Process()
                {
                    var settings = new Settings
                    {
                        First = 1,
                        Second = 2,
                    };
                }
            }
            """);
    }
}

