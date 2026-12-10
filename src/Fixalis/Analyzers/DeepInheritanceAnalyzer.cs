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
public sealed class DeepInheritanceAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// The number of source-declared base types at which an inheritance chain
    /// is considered deep. Metadata base types (framework types) and generated
    /// code are not counted.
    /// </summary>
    public const int SourceBaseDepthThreshold = 5;

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    private void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } type)
        {
            return;
        }

        if (GeneratedCodeHelpers.IsGenerated(type))
        {
            return;
        }

        if (CountSourceBaseTypes(type) < SourceBaseDepthThreshold)
        {
            return;
        }

        var location = type.Locations.FirstOrDefault(static location => location.IsInSource);
        if (location is null)
        {
            return;
        }

        ReportDiagnostic(context, DiagnosticsFactory.CreateFXL0079(location));
    }

    private static int CountSourceBaseTypes(INamedTypeSymbol type)
    {
        int count = 0;
        for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType.DeclaringSyntaxReferences.Length == 0)
            {
                break;
            }

            count++;
        }

        return count;
    }
}

