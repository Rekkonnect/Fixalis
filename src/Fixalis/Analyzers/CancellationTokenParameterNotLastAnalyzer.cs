// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;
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
public sealed class CancellationTokenParameterNotLastAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string CancellationTokenMetadataName = "System.Threading.CancellationToken";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeMethod,
            SymbolKind.Method);

        context.RegisterSyntaxNodeAction(
            AnalyzeLocalFunction,
            SyntaxKind.LocalFunctionStatement);
    }

    private void AnalyzeMethod(SymbolAnalysisContext context)
    {
        var method = (IMethodSymbol)context.Symbol;
        AnalyzeParameters(context, method.Parameters, method.Locations.FirstOrDefault());
    }

    private void AnalyzeLocalFunction(SyntaxNodeAnalysisContext context)
    {
        var syntax = (LocalFunctionStatementSyntax)context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(syntax, context.CancellationToken);
        if (symbol is IMethodSymbol method)
        {
            AnalyzeParameters(context, method.Parameters, method.Locations.FirstOrDefault());
        }
    }

    private static void AnalyzeParameters(
        AnalysisContextUnion context,
        ImmutableArray<IParameterSymbol> parameters,
        Location? location)
    {
        if (location is null || !HasMisplacedCancellationToken(parameters))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0054(location));
    }

    private static bool HasMisplacedCancellationToken(ImmutableArray<IParameterSymbol> parameters)
    {
        for (var i = 0; i < parameters.Length; i++)
        {
            if (!IsCancellationToken(parameters[i].Type))
            {
                continue;
            }

            // A CT followed only by params parameters is allowed; otherwise it
            // must be the last parameter.
            for (var j = i + 1; j < parameters.Length; j++)
            {
                if (!parameters[j].IsParams)
                {
                    return true;
                }
            }

            return false;
        }

        return false;
    }

    private static bool IsCancellationToken(ITypeSymbol type)
    {
        return type.ToDisplayString() == CancellationTokenMetadataName;
    }
}

