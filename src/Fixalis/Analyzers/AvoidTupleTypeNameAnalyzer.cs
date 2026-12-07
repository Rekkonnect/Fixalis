// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class AvoidTupleTypeNameAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeGenericName,
            SyntaxKind.GenericName);
    }

    private void AnalyzeGenericName(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not GenericNameSyntax genericName ||
            context.SemanticModel.GetSymbolInfo(genericName, context.CancellationToken).Symbol is not INamedTypeSymbol namedType)
        {
            return;
        }

        var typeName = namedType.Name;
        if (typeName is not ("ValueTuple" or "Tuple") ||
            namedType.ContainingNamespace.ToDisplayString() != "System")
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0022(genericName.Identifier.GetLocation(), typeName));
    }
}

