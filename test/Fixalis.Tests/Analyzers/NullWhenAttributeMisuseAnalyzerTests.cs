// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class NullWhenAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<NullWhenAttributeMisuseAnalyzer>
{
    [Test]
    public async Task NotNullWhenOnNonBooleanMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public string GetString([[|NotNullWhen(true)|]] string? value)
                {
                    return "value";
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenOnVoidMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void DoSomething([[|NotNullWhen(true)|]] string? value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenOnBooleanMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public bool TryGetValue([NotNullWhen(true)] out string? value)
                {
                    value = "test";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task MaybeNullWhenOnBooleanMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public bool TryGetValue([MaybeNullWhen(false)] out string? value)
                {
                    value = null;
                    return false;
                }
            }
            """);
    }

    [Test]
    public async Task UserDefinedNotNullWhenAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class NotNullWhenAttribute : Attribute
            {
            }

            public class Program
            {
                public bool TryGetValue([NotNullWhen] string? value)
                {
                    return value is not null;
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenInNestedType_ReportsDiagnostic()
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
                    public void Process([[|NotNullWhen(true)|]] string? value)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoParameters_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void Process(
                    [[|NotNullWhen(true)|]] string? first,
                    [[|MaybeNullWhen(false)|]] string? second)
                {
                }
            }
            """);
    }
}

