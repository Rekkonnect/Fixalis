// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Base class for Fixalis analyzers. Reporting is direct; there is no
/// licensing, compilation scanning, or deferred callback work here.
/// </summary>
public abstract class FixalisDiagnosticAnalyzer : CSharpDiagnosticAnalyzer
{
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
    }

    protected static void ReportDiagnostic(AnalysisContextUnion context, Diagnostic diagnostic)
    {
        context.ReportDiagnostic(diagnostic);
    }
}

