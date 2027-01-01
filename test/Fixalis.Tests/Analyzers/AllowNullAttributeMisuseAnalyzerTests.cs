// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AllowNullAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<AllowNullAttributeMisuseAnalyzer>
{
    [Test]
    public async Task AllowNullOnValueTypeProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|AllowNull|]]
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task AllowNullOnNullableProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|AllowNull|]]
                public string? Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task AllowNullOnOutParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void Store([[|AllowNull|]] out string value)
                {
                    value = "";
                }
            }
            """);
    }

    [Test]
    public async Task AllowNullOnNonNullableProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [AllowNull]
                public string Value { get; set; } = "";
            }
            """);
    }

    [Test]
    public async Task AllowNullOnNonNullableParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void Store([AllowNull] string value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task AllowNullInNullableObliviousContext_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable disable

            namespace Example;

            public class Program
            {
                [AllowNull]
                public string Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task TwoMisusedAttributes_ReportEach()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|AllowNull|]]
                public int First { get; set; }

                [[|AllowNull|]]
                public int Second { get; set; }
            }
            """);
    }

    [Test]
    public async Task AllowNullOnValueTypeField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|AllowNull|]]
                private int _value;

                public int Get() => _value;
            }
            """);
    }

    [Test]
    public async Task OtherCodeAnalysisAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [return: MaybeNull]
                public string? GetValue() => null;
            }
            """);
    }
}


