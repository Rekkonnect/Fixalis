// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using System.Diagnostics.CodeAnalysis;

namespace Fixalis.Tests.Analyzers;

public static class AnalysisTestErgonomics
{
    // These extensions are defined to allow inferring the type name via an instance
    // which goes unused in all code paths; hence it may also be passed as null
    // So long as the type is inferred, avoiding the need to define a Verify alias
    // as shown in the docs
    // (https://github.com/dotnet/roslyn-sdk/blob/main/src/Microsoft.CodeAnalysis.Testing/README.md#imports)
    public static async Task VerifyAnalyzerAsync<TAnalyzer, TTest, TVerifier>(
        this AnalyzerVerifier<TAnalyzer, TTest, TVerifier>? _,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string source,
        params DiagnosticResult[] expected)
           where TAnalyzer : DiagnosticAnalyzer, new()
           where TTest : AnalyzerTest<TVerifier>, new()
           where TVerifier : IVerifier, new()
    {
        await AnalyzerVerifier<TAnalyzer, TTest, TVerifier>
            .VerifyAnalyzerAsync(source, expected);
    }

    public static DiagnosticResult Diagnostic<TAnalyzer, TTest, TVerifier>(
        this AnalyzerVerifier<TAnalyzer, TTest, TVerifier>? _,
        DiagnosticDescriptor descriptor)
           where TAnalyzer : DiagnosticAnalyzer, new()
           where TTest : AnalyzerTest<TVerifier>, new()
           where TVerifier : IVerifier, new()
    {
        return AnalyzerVerifier<TAnalyzer, TTest, TVerifier>
            .Diagnostic(descriptor);
    }

    public static DiagnosticResult Diagnostic<TAnalyzer, TTest, TVerifier>(
        this AnalyzerVerifier<TAnalyzer, TTest, TVerifier>? _,
        string diagnosticId)
           where TAnalyzer : DiagnosticAnalyzer, new()
           where TTest : AnalyzerTest<TVerifier>, new()
           where TVerifier : IVerifier, new()
    {
        return AnalyzerVerifier<TAnalyzer, TTest, TVerifier>
            .Diagnostic(diagnosticId);
    }
}

