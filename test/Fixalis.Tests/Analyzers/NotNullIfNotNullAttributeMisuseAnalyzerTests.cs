// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class NotNullIfNotNullAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<NotNullIfNotNullAttributeMisuseAnalyzer>
{
    [Test]
    public async Task MissingParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [return: NotNullIfNotNull([|"missing"|])]
                public string? GetValue(string? value)
                {
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task ExistingParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [return: NotNullIfNotNull("value")]
                public string? GetValue(string? value)
                {
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task EmptyParameterName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [return: NotNullIfNotNull("")]
                public string? GetValue(string? value)
                {
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task PropertyAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [NotNullIfNotNull("value")]
                public string? Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task MethodAttributeMissingParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public string? GetValue([NotNullIfNotNull([|"missing"|])] string? value)
                {
                    return value;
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
                    [return: NotNullIfNotNull([|"missing"|])]
                    public string? GetValue(string? value)
                    {
                        return value;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoMethods_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [return: NotNullIfNotNull([|"first"|])]
                public string? GetFirst(string? value)
                {
                    return value;
                }

                [return: NotNullIfNotNull([|"second"|])]
                public string? GetSecond(string? value)
                {
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task NamedParameterArgument_ReportsOnArgumentExpression()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [return: NotNullIfNotNull(parameterName: [|"missing"|])]
                public string? GetValue(string? value)
                {
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task ConstantArgument_ReportsOnArgumentExpression()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private const string Missing = "missing";

                [return: NotNullIfNotNull([|Missing|])]
                public string? GetValue(string? value)
                {
                    return value;
                }
            }
            """);
    }
}

