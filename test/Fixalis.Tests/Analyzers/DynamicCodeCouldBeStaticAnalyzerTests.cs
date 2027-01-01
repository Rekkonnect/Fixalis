// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DynamicCodeCouldBeStaticAnalyzerTests
    : BaseDiagnosticTests<DynamicCodeCouldBeStaticAnalyzer>
{
    [Test]
    public async Task DynamicInvocation_AllCallersShareSurface_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    [|value.GetAccess(1)|];
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task DynamicProperty_AllCallersShareSurface_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int Value => 1;
            }

            public class SecondAccessor
            {
                public int Value => 2;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    var result = [|value.Value|];
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task DynamicLocalFromParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    dynamic copy = value;
                    [|copy.GetAccess(1)|];
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task DynamicInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    void Local()
                    {
                        [|value.GetAccess(1)|];
                    }

                    Local();
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task DynamicInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    Action action = () => [|value.GetAccess(1)|];
                    action();
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task OneCallerLacksMember_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                public int Other(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    value.GetAccess(1);
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task OneCallerPassesDynamic_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    value.GetAccess(1);
                }

                public void Run(dynamic input)
                {
                    Process(input);
                    Process(new FirstAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task NoCallers_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(dynamic value)
                {
                    value.GetAccess(1);
                }
            }
            """);
    }

    [Test]
    public async Task MetadataCaller_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(dynamic value)
                {
                    value.Count();
                }

                public void Run()
                {
                    Process(new List<int>());
                }
            }
            """);
    }

    [Test]
    public async Task DifferentParameterType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                public int GetAccess(string value) => value.Length;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    value.GetAccess(1);
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task StaticallyTyped_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(Program obj)
                {
                    obj.DoSomething();
                }

                public void DoSomething() { }
            }
            """);
    }

    [Test]
    public async Task DynamicReturnedMemberAccess_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    var value = GetDynamic().Property;
                }

                public dynamic GetDynamic() => new object();
            }
            """);
    }

    [Test]
    public async Task DynamicParameterOnly_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(dynamic value)
                {
                    System.Console.WriteLine("no dynamic operations");
                }
            }
            """);
    }

    [Test]
    public async Task DynamicLocalAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    dynamic value = 1;
                    _ = value;
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDynamicOperations_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
                public string Name => "first";
            }

            public class SecondAccessor
            {
                public int GetAccess(int value) => value;
                public string Name => "second";
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    [|value.GetAccess(1)|];
                    var name = [|value.Name|];
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task OneCallerMemberNotPublic_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstAccessor
            {
                public int GetAccess(int value) => value;
            }

            public class SecondAccessor
            {
                private int GetAccess(int value) => value;
            }

            public class Program
            {
                public void Process(dynamic value)
                {
                    value.GetAccess(1);
                }

                public void Run()
                {
                    Process(new FirstAccessor());
                    Process(new SecondAccessor());
                }
            }
            """);
    }

    [Test]
    public async Task DynamicArgumentForStaticParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result("key", [|y|]);
                }

                private static int Result(string key, int value) => value;
            }
            """);
    }

    [Test]
    public async Task DynamicArgumentForInstanceParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    dynamic y = 90;
                    var result = Consume("key", [|y|]);
                }

                private int Consume(string key, int value) => value;
            }
            """);
    }

    [Test]
    public async Task MultipleDynamicArguments_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic first = 90;
                    dynamic second = "text";
                    var result = Combine([|first|], [|second|]);
                }

                private static int Combine(int first, string second) => first;
            }
            """);
    }

    [Test]
    public async Task ExplicitDynamicCastArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result("key", (int)y);
                }

                private static int Result(string key, int value) => value;
            }
            """);
    }

    [Test]
    public async Task ObjectParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result("key", y);
                }

                private static int Result(string key, object value) => value.GetHashCode();
            }
            """);
    }

    [Test]
    public async Task DynamicParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result("key", y);
                }

                private static int Result(string key, dynamic value) => 0;
            }
            """);
    }

    [Test]
    public async Task ParamsParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result(y);
                }

                private static int Result(params object[] values) => 0;
            }
            """);
    }

    [Test]
    public async Task OptionalParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result("key", y);
                }

                private static int Result(string key, int value = 0) => value;
            }
            """);
    }

    [Test]
    public async Task OverloadedArity_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result("key", y);
                }

                private static int Result(string key, int value) => value;

                private static int Result(int key, int value) => value;
            }
            """);
    }

    [Test]
    public async Task FewerArgumentsThanParameters_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Program
            {
                public static void Main()
                {
                    dynamic y = 90;
                    var result = Result(y);
                }

                private static int Result(string key, int value = 0) => value;
            }
            """);
    }

    [Test]
    public async Task DynamicReceiver_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Sample
            {
                public int Add(int left, int right) => left + right;
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    dynamic y = 90;
                    value.Add(1, y);
                }
            }
            """);
    }
}

