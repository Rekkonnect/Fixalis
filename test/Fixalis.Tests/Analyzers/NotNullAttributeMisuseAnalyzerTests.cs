// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class NotNullAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<NotNullAttributeMisuseAnalyzer>
{
    [Test]
    public async Task NotNullOnValueTypeProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|NotNull|]]
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task NotNullOnNonNullableProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [[|NotNull|]]
                public string Value { get; set; } = "";
            }
            """);
    }

    [Test]
    public async Task NotNullOnByValueParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void Assign([[|NotNull|]] string? value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NotNullOnOutParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                public void TryGet([NotNull] out string? value)
                {
                    value = "";
                }
            }
            """);
    }

    [Test]
    public async Task NotNullOnNullableField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [NotNull]
                private string? _value;

                public string GetValue() => _value!;
            }
            """);
    }

    [Test]
    public async Task NotNullInNullableObliviousContext_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable disable

            namespace Example;

            public class Program
            {
                [NotNull]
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
                [[|NotNull|]]
                public int First { get; set; }

                [[|NotNull|]]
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
                [return: MaybeNull]
                public string GetValue() => "";
            }
            """);
    }

    [Test]
    public async Task NotNullOnReturnTarget_ReportsMisuseAndAcceptsValidUse()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                [return: [|NotNull|]]
                public int GetNumber() => 0;

                [return: NotNull]
                public string? GetText() => "value";
            }
            """);
    }
}


