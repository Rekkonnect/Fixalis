// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DuplicateOverrideLogicAnalyzerTests
    : BaseDiagnosticTests<DuplicateOverrideLogicAnalyzer>
{
    [Test]
    public async Task IdenticalOverrideBodies_ReportDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                    Console.WriteLine(value);
                }
            }

            public class LeftService : BaseService
            {
                public override void [|Process|](int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }
            }

            public class RightService : BaseService
            {
                public override void [|Process|](int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task CrossFileIdenticalOverrides_ReportDiagnostic()
    {
        await TestCodeAsync(
            [
                new TestSourceFile(
                    "BaseService.cs",
                    """
                    namespace Example;

                    public class BaseService
                    {
                        public virtual void Process(int value)
                        {
                        }
                    }
                    """),
                new TestSourceFile(
                    "LeftService.cs",
                    """
                    using System;

                    namespace Example;

                    public class LeftService : BaseService
                    {
                        public override void [|Process|](int value)
                        {
                            int doubled = value * 2;
                            int tripled = value * 3;
                            int sum = doubled + tripled;
                            Console.WriteLine(sum);
                            Console.WriteLine(doubled - tripled);
                            Console.WriteLine(value);
                        }
                    }
                    """),
                new TestSourceFile(
                    "RightService.cs",
                    """
                    using System;

                    namespace Example;

                    public class RightService : BaseService
                    {
                        public override void [|Process|](int value)
                        {
                            int doubled = value * 2;
                            int tripled = value * 3;
                            int sum = doubled + tripled;
                            Console.WriteLine(sum);
                            Console.WriteLine(doubled - tripled);
                            Console.WriteLine(value);
                        }
                    }
                    """),
            ]);
    }

    [Test]
    public async Task DifferentOverrideBodies_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                    Console.WriteLine(value);
                }
            }

            public class LeftService : BaseService
            {
                public override void Process(int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }
            }

            public class RightService : BaseService
            {
                public override void Process(int value)
                {
                    int doubled = value * 4;
                    int tripled = value * 5;
                    int difference = doubled - tripled;
                    Console.WriteLine(difference);
                    Console.WriteLine(doubled + tripled);
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task SingleOverride_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                    Console.WriteLine(value);
                }
            }

            public class LeftService : BaseService
            {
                public override void Process(int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task ThreeIdenticalOverrides_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                }
            }

            public class FirstService : BaseService
            {
                public override void [|Process|](int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }
            }

            public class SecondService : BaseService
            {
                public override void [|Process|](int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }
            }

            public class ThirdService : BaseService
            {
                public override void [|Process|](int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task TooShortOverrideBodies_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                }
            }

            public class LeftService : BaseService
            {
                public override void Process(int value)
                {
                    int a = value;
                    int b = a;
                    int c = b;
                    int d = c;
                }
            }

            public class RightService : BaseService
            {
                public override void Process(int value)
                {
                    int a = value;
                    int b = a;
                    int c = b;
                    int d = c;
                }
            }
            """);
    }

    [Test]
    public async Task NestedSiblings_ReportDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                }
            }

            public class Container
            {
                public class LeftService : BaseService
                {
                    public override void [|Process|](int value)
                    {
                        int doubled = value * 2;
                        int tripled = value * 3;
                        int sum = doubled + tripled;
                        Console.WriteLine(sum);
                        Console.WriteLine(doubled - tripled);
                        Console.WriteLine(value);
                    }
                }

                public class RightService : BaseService
                {
                    public override void [|Process|](int value)
                    {
                        int doubled = value * 2;
                        int tripled = value * 3;
                        int sum = doubled + tripled;
                        Console.WriteLine(sum);
                        Console.WriteLine(doubled - tripled);
                        Console.WriteLine(value);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoOverrideGroups_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void First(int value)
                {
                }

                public virtual void Second(int value)
                {
                }
            }

            public class LeftService : BaseService
            {
                public override void [|First|](int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }

                public override void [|Second|](int value)
                {
                    string text = value.ToString();
                    string upper = text.ToUpperInvariant();
                    string lower = text.ToLowerInvariant();
                    Console.WriteLine(upper);
                    Console.WriteLine(lower);
                    Console.WriteLine(text);
                }
            }

            public class RightService : BaseService
            {
                public override void [|First|](int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    int sum = doubled + tripled;
                    Console.WriteLine(sum);
                    Console.WriteLine(doubled - tripled);
                    Console.WriteLine(value);
                }

                public override void [|Second|](int value)
                {
                    string text = value.ToString();
                    string upper = text.ToUpperInvariant();
                    string lower = text.ToLowerInvariant();
                    Console.WriteLine(upper);
                    Console.WriteLine(lower);
                    Console.WriteLine(text);
                }
            }
            """);
    }

    [Test]
    public async Task GeneratedOverrides_NoDiagnostics()
    {
        await TestCodeAsync(
            [
                new TestSourceFile(
                    "BaseService.cs",
                    """
                    namespace Example;

                    public class BaseService
                    {
                        public virtual void Process(int value)
                        {
                        }
                    }
                    """),
                new TestSourceFile(
                    "Generated.g.cs",
                    """
                    // <auto-generated/>
                    using System;

                    namespace Example;

                    public partial class LeftService : BaseService
                    {
                        public override void Process(int value)
                        {
                            int doubled = value * 2;
                            int tripled = value * 3;
                            int sum = doubled + tripled;
                            Console.WriteLine(sum);
                            Console.WriteLine(doubled - tripled);
                            Console.WriteLine(value);
                        }
                    }

                    public partial class RightService : BaseService
                    {
                        public override void Process(int value)
                        {
                            int doubled = value * 2;
                            int tripled = value * 3;
                            int sum = doubled + tripled;
                            Console.WriteLine(sum);
                            Console.WriteLine(doubled - tripled);
                            Console.WriteLine(value);
                        }
                    }
                    """),
                new TestSourceFile(
                    "GeneratedPartial.cs",
                    """
                    namespace Example;

                    public partial class LeftService;
                    public partial class RightService;
                    """),
            ]);
    }
}

