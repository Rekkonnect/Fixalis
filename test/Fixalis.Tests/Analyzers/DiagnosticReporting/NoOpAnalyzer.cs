// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Tests.Analyzers.DiagnosticReporting;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
#pragma warning disable RS1036 // Specify analyzer banned API enforcement setting
#pragma warning disable RS1041 // Compiler extensions should be implemented in assemblies targeting netstandard2.0
/// <summary>
/// An analyzer that does nothing and reports no diagnostic. Useful as a mock
/// analyzer type to be used in tests that require an analyzer instance be
/// passed to emulate execution. Those tests will usually involve code fixes
/// that operate on Roslyn-reported diagnostics, whose analyzers are executed
/// without our intervention.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoOpAnalyzer : CSharpDiagnosticAnalyzer
#pragma warning restore RS1041 // Compiler extensions should be implemented in assemblies targeting netstandard2.0
#pragma warning restore RS1036 // Specify analyzer banned API enforcement setting
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
{
    protected override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxltDiagnosticDescriptorStorage>.Instance;

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);
    }
}

