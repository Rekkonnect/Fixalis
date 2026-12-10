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
public sealed class AsyncVoidAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeMethod,
            SymbolKind.Method);
    }

    private void AnalyzeMethod(SymbolAnalysisContext context)
    {
        var method = (IMethodSymbol)context.Symbol;

        if (!method.IsAsync)
        {
            return;
        }

        // async void: ReturnsVoid is true and the return type is System.Void.
        if (!method.ReturnsVoid)
        {
            return;
        }

        if (method.IsOverride)
        {
            return;
        }

        if (IsEventHandlerSignature(method))
        {
            return;
        }

        var location = method.Locations.FirstOrDefault();
        if (location is null)
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0064(location));
    }

    private static bool IsEventHandlerSignature(IMethodSymbol method)
    {
        if (method.Parameters.Length is not 2)
        {
            return false;
        }

        if (method.Parameters[0].Type.SpecialType is not SpecialType.System_Object)
        {
            return false;
        }

        return IsEventArgsOrDerived(method.Parameters[1].Type);
    }

    private static bool IsEventArgsOrDerived(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol;
            current is not null;
            current = current.BaseType)
        {
            if (current.Name == "EventArgs"
                && current.ContainingNamespace.ToDisplayString() == "System")
            {
                return true;
            }
        }

        return false;
    }
}

