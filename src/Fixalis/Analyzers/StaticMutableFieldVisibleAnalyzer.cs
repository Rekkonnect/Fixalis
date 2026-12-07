// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class StaticMutableFieldVisibleAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeField,
            SymbolKind.Field);
    }

    private void AnalyzeField(SymbolAnalysisContext context)
    {
        var field = (IFieldSymbol)context.Symbol;

        if (!field.IsStatic || field.IsReadOnly || field.IsConst)
        {
            return;
        }

        if (!IsExternallyVisible(field.DeclaredAccessibility))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0059(field.Locations[0]));
    }

    private static bool IsExternallyVisible(Accessibility accessibility)
    {
        return accessibility is
            Accessibility.Public
            or Accessibility.Protected
            or Accessibility.ProtectedOrInternal;
    }
}

