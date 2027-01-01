// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RedundantLocalFunctionParameterAnalyzerTests
    : BaseDiagnosticTests<RedundantLocalFunctionParameterAnalyzer>
{
    [Test]
    public async Task SingleCallSite_Reports()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled(int [|item|])
                    {
                        return item * 2;
                    }

                    Console.WriteLine(Doubled(value));
                }
            }
            """);
    }

    [Test]
    public async Task SeveralCallSites_Report()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled(int [|item|])
                    {
                        return item * 2;
                    }

                    Console.WriteLine(Doubled(value) + Doubled(value));
                }
            }
            """);
    }

    [Test]
    public async Task DifferentArguments_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value, int factor)
                {
                    int Doubled(int item)
                    {
                        return item * 2;
                    }

                    Console.WriteLine(Doubled(value) + Doubled(factor));
                }
            }
            """);
    }

    [Test]
    public async Task AssignedParameter_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled(int item)
                    {
                        return item * 2;
                    }

                    Console.WriteLine(Doubled(value));
                    value = 4;
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task StaticLocalFunction_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    static int Doubled(int item)
                    {
                        return item * 2;
                    }

                    Console.WriteLine(Doubled(value));
                }
            }
            """);
    }

    [Test]
    public async Task CallFromAnotherLocalFunction_Reports()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled(int [|item|])
                    {
                        return item * 2;
                    }

                    int Both()
                    {
                        return Doubled(value);
                    }

                    Console.WriteLine(Both());
                }
            }
            """);
    }

    [Test]
    public async Task TwoRedundantParameters_ReportEach()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value, int factor)
                {
                    int Combined(int [|first|], int [|second|])
                    {
                        return first + second;
                    }

                    Console.WriteLine(Combined(value, factor));
                }
            }
            """);
    }

    [Test]
    public async Task FieldArgument_Reports()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private readonly int _value = 3;

                public void Run()
                {
                    int Doubled(int [|item|])
                    {
                        return item * 2;
                    }

                    Console.WriteLine(Doubled(_value));
                }
            }
            """);
    }

    [Test]
    public async Task UnsupportedArgumentSource_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private static readonly int StaticValue = 3;

                public void Run()
                {
                    int local = 4;

                    int Doubled(int item)
                    {
                        return item * 2;
                    }

                    int Tripled(int item)
                    {
                        return item * 3;
                    }

                    Console.WriteLine(Doubled(local));
                    Console.WriteLine(Tripled(StaticValue));
                }
            }
            """);
    }

    [Test]
    public async Task ShadowedParameterName_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Outer(int item)
                    {
                        int Inner(int item)
                        {
                            return item;
                        }

                        return Inner(1) + item;
                    }

                    Console.WriteLine(Outer(value));
                }
            }
            """);
    }

    [Test]
    public async Task NonPlainArguments_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int FromLiteral(int item) => item;
                    int FromNamed(int item) => item;
                    int FromRef(ref int item) => item;

                    Console.WriteLine(FromLiteral(4));
                    Console.WriteLine(FromNamed(item: value));

                    int local = 6;
                    Console.WriteLine(FromRef(ref local));
                }
            }
            """);
    }
}

