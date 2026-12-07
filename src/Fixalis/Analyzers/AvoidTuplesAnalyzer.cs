// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class AvoidTuplesAnalyzer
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
            SymbolKind.Event,
            SymbolKind.Parameter);

        context.RegisterOperationAction(
            AnalyzeVariableDeclarator,
            OperationKind.VariableDeclarator);
    }

    private void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        var type = GetTypeFromSymbol(context.Symbol);
        if (!IsTupleType(type))
        {
            return;
        }

        var location = GetLocation(context.Symbol);
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0021(location));
        }
    }

    private void AnalyzeVariableDeclarator(OperationAnalysisContext context)
    {
        if (context.Operation is not IVariableDeclaratorOperation
            {
                Symbol: { } local,
                Initializer.Value: { } value,
            } ||
            !IsTupleType(local.Type))
        {
            return;
        }

        var location = value.Syntax.GetLocation();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0021(location));
        }
    }
    private static ITypeSymbol? GetTypeFromSymbol(ISymbol symbol)
    {
        return symbol switch
        {
            IMethodSymbol method => method.ReturnType,
            IPropertySymbol prop => prop.Type,
            IFieldSymbol field => field.Type,
            IEventSymbol evt => evt.Type,
            IParameterSymbol param => param.Type,
            _ => null
        };
    }

    private static bool IsTupleType(ITypeSymbol? type)
    {
        if (type is null)
        {
            return false;
        }

        if (type is not INamedTypeSymbol namedType)
        {
            return false;
        }

        return namedType.IsTupleType;
    }

    private static Location? GetLocation(ISymbol symbol)
    {
        if (symbol is IMethodSymbol method)
        {
            return method.Locations.FirstOrDefault();
        }

        if (symbol is IPropertySymbol prop)
        {
            return prop.Locations.FirstOrDefault();
        }

        if (symbol is IFieldSymbol field)
        {
            return field.Locations.FirstOrDefault();
        }

        if (symbol is IEventSymbol evt)
        {
            return evt.Locations.FirstOrDefault();
        }

        if (symbol is IParameterSymbol param)
        {
            return param.Locations.FirstOrDefault();
        }

        return null;
    }
}

