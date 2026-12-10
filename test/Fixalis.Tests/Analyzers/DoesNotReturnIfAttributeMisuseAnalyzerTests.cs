// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DoesNotReturnIfAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<DoesNotReturnIfAttributeMisuseAnalyzer>
{
    [Test]
    public async Task BooleanParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void ThrowIf([DoesNotReturnIf(true)] bool condition)
                {
                    if (condition)
                    {
                        throw new InvalidOperationException();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonBooleanParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void Process([[|DoesNotReturnIf(true)|]] string? value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task UserDefinedAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class DoesNotReturnIfAttribute : Attribute
            {
                public DoesNotReturnIfAttribute(bool value)
                {
                }
            }

            public class Program
            {
                public void Process([DoesNotReturnIf(true)] string? value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task IntParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void Process([[|DoesNotReturnIf(true)|]] int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticBooleanParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public static void ThrowIf([DoesNotReturnIf(false)] bool condition)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public void Process([[|DoesNotReturnIf(true)|]] string? value)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoParameters_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void Process(
                    [[|DoesNotReturnIf(true)|]] string? first,
                    [[|DoesNotReturnIf(false)|]] int second)
                {
                }
            }
            """);
    }
}

