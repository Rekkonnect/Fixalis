// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class MaybeNullAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<MaybeNullAttributeMisuseAnalyzer>
{
    [Test]
    public async Task MaybeNullOnValueTypeProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|MaybeNull|]]
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task MaybeNullOnNullableField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|MaybeNull|]]
                private string? _value;
            }
            """);
    }

    [Test]
    public async Task MaybeNullOnByValueParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void Fill([[|MaybeNull|]] string? value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task MaybeNullOnNonNullableProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [MaybeNull]
                public string Value { get; set; } = "";
            }
            """);
    }

    [Test]
    public async Task MaybeNullOnOutParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void Get([MaybeNull] out string value)
                {
                    value = "";
                }
            }
            """);
    }

    [Test]
    public async Task MaybeNullInNullableObliviousContext_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable disable

            namespace Example;

            public class Program
            {
                [MaybeNull]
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
                [[|MaybeNull|]]
                public int First { get; set; }

                [[|MaybeNull|]]
                public int Second { get; set; }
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
                [return: NotNull]
                public string? GetValue() => "value";
            }
            """);
    }

    [Test]
    public async Task MaybeNullOnReturnTarget_ReportsMisuseAndAcceptsValidUse()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [return: [|MaybeNull|]]
                public int GetNumber() => 0;

                [return: MaybeNull]
                public string GetText() => "";
            }
            """);
    }
}


