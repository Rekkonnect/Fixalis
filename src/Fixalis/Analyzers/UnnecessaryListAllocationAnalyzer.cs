// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class UnnecessaryListAllocationAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeObjectCreation,
            OperationKind.ObjectCreation);
    }

    private void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        if (context.Operation is not IObjectCreationOperation objectCreation)
        {
            return;
        }

        if (objectCreation.Type is null || !IsListType(objectCreation.Type))
        {
            return;
        }

        if (objectCreation.Arguments.Length > 0)
        {
            return;
        }

        // An initializer supplies elements, so the allocation is not unnecessary.
        if (objectCreation.Initializer is not null)
        {
            return;
        }

        var location = objectCreation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0037(location));
    }

    private static bool IsListType(ITypeSymbol type)
    {
        return type is INamedTypeSymbol { IsGenericType: true } namedType
            && namedType.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>";
    }
}

