// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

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
                    value = "changed";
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
                    value = new object();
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
                    value = null!;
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
    public async Task OverrideParameter_ReportsOnlyBaseDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Base
            {
                public virtual void Handle(ref string [|value|])
                {
                    value = "base";
                }
            }

            public class Derived : Base
            {
                public override void Handle(ref string value)
                {
                    value = "derived";
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceImplementation_ReportsOnlyInterfaceDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IHandler
            {
                void Handle(ref string [|value|]);
            }

            public class Handler : IHandler
            {
                public void Handle(ref string value)
                {
                    value = "handled";
                }
            }
            """);
    }

    [Test]
    public async Task ExplicitInterfaceImplementation_NoAdditionalDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IHandler
            {
                void Handle(ref string [|value|]);
            }

            public class Handler : IHandler
            {
                void IHandler.Handle(ref string value)
                {
                    value = "handled";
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
                    value = "processed";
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
                        value = new object();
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
                    first = "changed";
                    second = new object();
                }
            }
            """);
    }
}

