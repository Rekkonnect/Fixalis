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
public sealed class PreferNamedTupleFieldsAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeSymbol,
            SymbolKind.Method,
            SymbolKind.Property,
            SymbolKind.Field,
            SymbolKind.Parameter);
    }

    private void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        var type = GetTypeFromSymbol(context.Symbol);
        if (!IsTupleType(type))
        {
            return;
        }

        var tupleType = (INamedTypeSymbol)type;
        var fields = tupleType.TupleElements;
        if (!fields.Any(field => string.IsNullOrEmpty(field.Name) || field.Name.StartsWith("Item")))
        {
            return;
        }

        var location = GetLocation(context.Symbol);
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0023(location, string.Empty));
        }
    }

    private static ITypeSymbol GetTypeFromSymbol(ISymbol symbol)
    {
        return symbol switch
        {
            IMethodSymbol method => method.ReturnType,
            IPropertySymbol prop => prop.Type,
            IFieldSymbol field => field.Type,
            IParameterSymbol param => param.Type,
            _ => throw new ArgumentOutOfRangeException(nameof(symbol)),
        };
    }

    private static bool IsTupleType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType)
        {
            return false;
        }

        return namedType.IsTupleType;
    }

    private static Location? GetLocation(ISymbol symbol)
    {
        return symbol.Locations.FirstOrDefault();
    }
}

