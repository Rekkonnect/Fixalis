// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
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
}

