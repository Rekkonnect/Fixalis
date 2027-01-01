// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DisallowNullAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<DisallowNullAttributeMisuseAnalyzer>
{
    [Test]
    public async Task DisallowNullOnValueTypeProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|DisallowNull|]]
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task DisallowNullOnNonNullableProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|DisallowNull|]]
                public string Value { get; set; } = "";
            }
            """);
    }

    [Test]
    public async Task DisallowNullOnOutParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void Store([[|DisallowNull|]] out string? value)
                {
                    value = "";
                }
            }
            """);
    }

    [Test]
    public async Task DisallowNullOnNullableProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [DisallowNull]
                public string? Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task DisallowNullOnNullableParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void Store([DisallowNull] string? value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task DisallowNullInNullableObliviousContext_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable disable

            namespace Example;

            public class Program
            {
                [DisallowNull]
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
                [[|DisallowNull|]]
                public int First { get; set; }

                [[|DisallowNull|]]
                public int Second { get; set; }
            }
            """);
    }

    [Test]
    public async Task DisallowNullOnValueTypeField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|DisallowNull|]]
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


