// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnnecessaryRefOnReferenceTypeAnalyzerTests
    : BaseDiagnosticTests<UnnecessaryRefOnReferenceTypeAnalyzer>
{
    [Test]
    public async Task RefStringParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string [|value|])
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task RefObjectParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref object [|value|])
                {
                    Console.WriteLine(value.ToString());
                }
            }
            """);
    }

    [Test]
    public async Task RefInterfaceParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref IDisposable [|value|])
                {
                    value.Dispose();
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterAssigned_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    value = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterAssignedNewObject_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref object value)
                {
                    value = new object();
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterPassedByRef_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    Update(ref value);
                }

                private static void Update(ref string value)
                {
                    value = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterPassedByOut_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    Update(out value);
                }

                private static void Update(out string value)
                {
                    value = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterPassedThroughInterlocked_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    Interlocked.Exchange(ref value, "changed");
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterRefAlias_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    ref string alias = ref value;
                    alias = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterRefReturn_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public ref string Handle(ref string value)
                {
                    return ref value;
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterCompoundAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    value += "changed";
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterCoalesceAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string? value)
                {
                    value ??= "changed";
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterDeconstructionAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    (value, var length) = ("changed", 0);
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterPassedAsIn_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string [|value|])
                {
                    Read(in value);
                }

                private static void Read(in string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterExpressionBody_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string [|value|]) => Console.WriteLine(value);
            }
            """);
    }

    [Test]
    public async Task RefParameterConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Program(ref string [|value|])
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Outer()
                {
                    void Local(ref string [|value|]) => Console.WriteLine(value);

                    string text = string.Empty;
                    Local(ref text);
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterIncrement_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Counter
            {
                public static Counter operator ++(Counter value) => value;
            }

            public class Program
            {
                public void Handle(ref Counter value)
                {
                    value++;
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterParenthesizedAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string value)
                {
                    (value) = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterPartialDeclaration_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public partial class Program
            {
                partial void Handle(ref string value);
            }
            """);
    }

    [Test]
    public async Task RefParameterNameofOnly_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string [|value|])
                {
                    Console.WriteLine(nameof(value));
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterConstrainedTypeParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle<T>(ref T [|value|])
                    where T : class
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterUnconstrainedTypeParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle<T>(ref T value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task RefPointerParameter_ReportsDiagnostic()
    {
        Test.SolutionTransforms.Add((solution, projectId) =>
        {
            var project = solution.GetProject(projectId)!;
            return solution.WithProjectCompilationOptions(
                projectId,
                ((CSharpCompilationOptions)project.CompilationOptions!).WithAllowUnsafe(true));
        });

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public unsafe void Handle(ref int* [|value|])
                {
                }
            }
            """);
    }

    [Test]
    public async Task RefFunctionPointerParameter_ReportsDiagnostic()
    {
        Test.SolutionTransforms.Add((solution, projectId) =>
        {
            var project = solution.GetProject(projectId)!;
            return solution.WithProjectCompilationOptions(
                projectId,
                ((CSharpCompilationOptions)project.CompilationOptions!).WithAllowUnsafe(true));
        });

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public unsafe void Handle(ref delegate*<void> [|value|])
                {
                }
            }
            """);
    }

    [Test]
    public async Task RefValueTypeParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref int value)
                {
                    value = 10;
                }
            }
            """);
    }

    [Test]
    public async Task RefStructParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Point
            {
                public int X;
            }

            public class Program
            {
                public void Handle(ref Point value)
                {
                    value.X = 10;
                }
            }
            """);
    }

    [Test]
    public async Task OutReferenceTypeParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(out string value)
                {
                    value = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task InReferenceTypeParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(in string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task ByValueReferenceTypeParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task OverrideParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Base
            {
                public virtual void Handle(ref string value)
                {
                    Console.WriteLine(value);
                }
            }

            public class Derived : Base
            {
                public override void Handle(ref string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task AbstractParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public abstract class Base
            {
                public abstract void Handle(ref string value);
            }

            public class Derived : Base
            {
                public override void Handle(ref string value)
                {
                    value = "changed";
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceDeclaration_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IHandler
            {
                void Handle(ref string value);
            }

            public class Handler : IHandler
            {
                public void Handle(ref string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task ExplicitInterfaceImplementation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IHandler
            {
                void Handle(ref string value);
            }

            public class Handler : IHandler
            {
                void IHandler.Handle(ref string value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task UnrelatedInterfaceMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Handler : IDisposable
            {
                public void Dispose()
                {
                }

                public void Process(ref string [|value|])
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task NestedTypeParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public void Handle(ref object [|value|])
                    {
                        Console.WriteLine(value);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleRefParameters_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string [|first|], ref object [|second|])
                {
                    Console.WriteLine(first);
                    Console.WriteLine(second);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleRefParameters_ReportsOnlyUnassigned()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Handle(ref string first, ref object [|second|])
                {
                    first = "changed";
                    Console.WriteLine(second);
                }
            }
            """);
    }
    [Test]
    public async Task MethodUsedAsDelegate_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public delegate void Handler(ref string value);

            public class Program
            {
                public void Handle(ref string value)
                {
                    Console.WriteLine(value);
                }

                public void Process()
                {
                    Handler handler = Handle;
                    string text = "value";
                    handler(ref text);
                }
            }
            """);
    }
}

