// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ConstantOnLhsAnalyzerTests
    : BaseDiagnosticTests<ConstantOnLhsAnalyzer>
{
    [Test]
    public async Task ConstantOnLhs_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if ([|10 == value|])
                    {
                        Console.WriteLine("equal");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantOnLhs_GreaterThan_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if ([|10 > value|])
                    {
                        Console.WriteLine("greater");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantOnRhs_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if (value == 10)
                    {
                        Console.WriteLine("equal");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NoConstant_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int a, int b)
                {
                    if (a == b)
                    {
                        Console.WriteLine("equal");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantOnLhs_NotEquals_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if ([|10 != value|])
                    {
                        Console.WriteLine("different");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantOnLhs_LessThan_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if ([|10 < value|])
                    {
                        Console.WriteLine("less");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantOnLhs_LessThanOrEqual_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if ([|10 <= value|])
                    {
                        Console.WriteLine("less or equal");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantOnLhs_GreaterThanOrEqual_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if ([|10 >= value|])
                    {
                        Console.WriteLine("greater or equal");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantPatternOnLhs_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if (value is 10)
                    {
                        Console.WriteLine("pattern");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ReferenceEquals_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(object value)
                {
                    if (ReferenceEquals(10, value))
                    {
                        Console.WriteLine("reference");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task BothOperandsConstant_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    if (10 == 20)
                    {
                        Console.WriteLine("constants");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    Func<bool> comparison = () => [|10 == value|];
                    Console.WriteLine(comparison());
                }
            }
            """);
    }

    [Test]
    public async Task ConstantInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    bool Compare() => [|10 == value|];
                    Console.WriteLine(Compare());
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
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if ([|10 == value|])
                    {
                        Console.WriteLine("equal");
                    }

                    if ([|0 < value|])
                    {
                        Console.WriteLine("positive");
                    }
                }
            }
            """);
    }
}

