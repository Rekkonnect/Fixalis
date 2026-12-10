// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AvoidTuplesAnalyzerTests
    : BaseDiagnosticTests<AvoidTuplesAnalyzer>
{
    [Test]
    public async Task TupleReturnType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public [|(int, int)|] GetValues()
                {
                    return (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task TupleParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process([|(int x, int y)|] values)
                {
                    System.Console.WriteLine(values.x);
                }
            }
            """);
    }

    [Test]
    public async Task TupleLocal_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|var|] values = (1, 2);
                    System.Console.WriteLine(values.Item1);
                }
            }
            """);
    }

    [Test]
    public async Task NamedTupleReturnType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public [|(int x, int y)|] GetValues()
                {
                    return (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task NoTuple_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int GetValue()
                {
                    return 42;
                }
            }
            """);
    }

    [Test]
    public async Task TupleProperty_ReportsDiagnosticOnceOnTheType()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public [|(int, int)|] Values { get; set; }
            }
            """);
    }

    [Test]
    public async Task TupleField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public [|(int, int)|] Values = (1, 2);
            }
            """);
    }

    [Test]
    public async Task TupleFieldWithMultipleDeclarators_ReportsOnce()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public [|(int, int)|] First = (1, 2), Second = (3, 4);
            }
            """);
    }

    [Test]
    public async Task NamedTupleInAssignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|(int a, int b)|] values = (1, 2);
                    System.Console.WriteLine(values.a);
                }
            }
            """);
    }

    [Test]
    public async Task NestedTuple_ReportsOneDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public [|((int, int), int)|] GetValues()
                {
                    return ((1, 2), 3);
                }
            }
            """);
    }

    [Test]
    public async Task TupleInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|(int, int)|] GetValues() => (1, 2);
                    System.Console.WriteLine(GetValues());
                }
            }
            """);
    }

    [Test]
    public async Task TupleInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    System.Func<[|(int, int)|]> factory = () => (1, 2);
                    System.Console.WriteLine(factory());
                }
            }
            """);
    }

    [Test]
    public async Task TupleInExplicitLambdaParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    System.Func<[|(int, int)|], int> read = pair => pair.Item1;
                    System.Console.WriteLine(read((1, 2)));
                }
            }
            """);
    }

    [Test]
    public async Task TupleInCollection_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    var values = new System.Collections.Generic.List<[|(int, int)|]>();
                    System.Console.WriteLine(values.Count);
                }
            }
            """);
    }

    [Test]
    public async Task TupleInGenericTypeArgument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    System.Collections.Generic.Dictionary<int, [|(int, int)|]> values = new();
                    System.Console.WriteLine(values.Count);
                }
            }
            """);
    }

    [Test]
    public async Task TupleArray_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|(int, int)|][] values = new [|(int, int)|][0];
                    System.Console.WriteLine(values.Length);
                }
            }
            """);
    }

    [Test]
    public async Task TupleLocalWithoutInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    [|(int, int)|] values;
                    values = (1, 2);
                    System.Console.WriteLine(values.Item1);
                }
            }
            """);
    }

    [Test]
    public async Task TupleInForeachVariable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(System.Collections.Generic.List<[|(int, int)|]> pairs)
                {
                    foreach ([|(int x, int y)|] item in pairs)
                    {
                        System.Console.WriteLine(item.x);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TupleInImplicitForeachVariable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(System.Collections.Generic.List<[|(int, int)|]> pairs)
                {
                    foreach ([|var|] item in pairs)
                    {
                        System.Console.WriteLine(item.Item1);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TupleInOutVariable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Get(out [|(int, int)|] value);
                    System.Console.WriteLine(value.Item1);
                }

                private static void Get(out [|(int, int)|] value)
                {
                    value = (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task TupleInImplicitOutVariable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Get(out [|var|] value);
                    System.Console.WriteLine(value.Item1);
                }

                private static void Get(out [|(int, int)|] value)
                {
                    value = (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleTuples_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public [|(int, int)|] GetValues()
                {
                    return (1, 2);
                }

                public void Process([|(int x, int y)|] values)
                {
                    [|var|] pair = (1, 2);
                    System.Console.WriteLine(values.x + pair.Item1);
                }
            }
            """);
    }

    [Test]
    public async Task DeconstructionDeclaration_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    var (first, second) = (1, 2);
                    System.Console.WriteLine(first + second);
                }
            }
            """);
    }

    [Test]
    public async Task ExplicitDeconstructionDeclaration_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int first, int second) = (1, 2);
                    System.Console.WriteLine(first + second);
                }
            }
            """);
    }

    [Test]
    public async Task ForeachDeconstruction_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
            #pragma warning disable FXL0021
                    var pairs = new System.Collections.Generic.List<(int, int)>();
            #pragma warning restore FXL0021
                    foreach (var (first, second) in pairs)
                    {
                        System.Console.WriteLine(first + second);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ExplicitForeachDeconstruction_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
            #pragma warning disable FXL0021
                    var pairs = new System.Collections.Generic.List<(int, int)>();
            #pragma warning restore FXL0021
                    foreach ((int first, int second) in pairs)
                    {
                        System.Console.WriteLine(first + second);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task OutVariableThenDeconstruction_ReportsOnlyTheOutVariables()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Get(out [|(int, int)|] pair);
                    Get(out [|var|] value);
                    var (first, second) = value;
                    System.Console.WriteLine(first + second);
                }

                private static void Get(out [|(int, int)|] value)
                {
                    value = (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task LocalFunctionWithTupleParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    void Consume([|(int x, int y)|] values)
                    {
                    }

                    Consume((1, 2));
                }
            }
            """);
    }
}

