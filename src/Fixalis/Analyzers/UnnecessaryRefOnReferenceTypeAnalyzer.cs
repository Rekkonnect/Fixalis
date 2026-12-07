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
public sealed class UnnecessaryRefOnReferenceTypeAnalyzer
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
        if (context.Symbol is not IMethodSymbol method)
        {
            return;
        }

        // Overrides and interface implementations cannot change their signature
        // without changing the member they implement, so report only there.
        if (HasFixedSignature(method))
        {
            return;
        }

        foreach (var parameter in method.Parameters)
        {
            if (parameter.RefKind != RefKind.Ref)
            {
                continue;
            }

            if (parameter.Type.IsValueType)
            {
                continue;
            }

            var location = parameter.Locations.FirstOrDefault();
            if (location is not null)
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0039(location));
            }
        }
    }

    private static bool HasFixedSignature(IMethodSymbol method)
    {
        if (method.IsOverride)
        {
            return true;
        }

        if (method.ExplicitInterfaceImplementations.Length > 0)
        {
            return true;
        }

        var containingType = method.ContainingType;
        if (containingType is null || containingType.TypeKind is TypeKind.Interface)
        {
            return false;
        }

        foreach (var interfaceType in containingType.AllInterfaces)
        {
            foreach (var interfaceMethod in interfaceType.GetMembers(method.Name).OfType<IMethodSymbol>())
            {
                var implementation = containingType.FindImplementationForInterfaceMember(interfaceMethod);
                if (SymbolEqualityComparer.Default.Equals(implementation, method))
                {
                    return true;
                }
            }
        }

        return false;
    }
}

