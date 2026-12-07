// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ThrowIfNullOnValueTypeAnalyzerTests
    : BaseDiagnosticTests<ThrowIfNullOnValueTypeAnalyzer>
{
    [Test]
    public async Task IntArgument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    [|ArgumentNullException.ThrowIfNull(value)|];
                }
            }
            """);
    }

    [Test]
    public async Task StructArgument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Payload
            {
                public int Value;
            }

            public class Program
            {
                public void Run(Payload payload)
                {
                    [|ArgumentNullException.ThrowIfNull(payload)|];
                }
            }
            """);
    }

    [Test]
    public async Task StructConstrainedGenericArgument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run<T>(T value)
                    where T : struct
                {
                    [|ArgumentNullException.ThrowIfNull(value)|];
                }
            }
            """);
    }

    [Test]
    public async Task NullableStringArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Run(string? value)
                {
                    ArgumentNullException.ThrowIfNull(value);
                }
            }
            """);
    }

    [Test]
    public async Task ObjectArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(object value)
                {
                    ArgumentNullException.ThrowIfNull(value);
                }
            }
            """);
    }

    [Test]
    public async Task UnconstrainedGenericArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run<T>(T value)
                {
                    ArgumentNullException.ThrowIfNull(value);
                }
            }
            """);
    }

    [Test]
    public async Task NullableValueTypeArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int? value)
                {
                    ArgumentNullException.ThrowIfNull(value);
                }
            }
            """);
    }

    [Test]
    public async Task UnrelatedThrowIfNull_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public static class Helpers
            {
                public static void ThrowIfNull(object? value)
                {
                }
            }

            public class Program
            {
                public void Run(int value)
                {
                    Helpers.ThrowIfNull(value);
                }
            }
            """);
    }

    [Test]
    public async Task InvocationInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    void Validate()
                    {
                        [|ArgumentNullException.ThrowIfNull(value)|];
                    }

                    Validate();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleValueTypeArguments_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int number, System.Guid identifier)
                {
                    [|ArgumentNullException.ThrowIfNull(number)|];
                    [|ArgumentNullException.ThrowIfNull(identifier)|];
                }
            }
            """);
    }
}

