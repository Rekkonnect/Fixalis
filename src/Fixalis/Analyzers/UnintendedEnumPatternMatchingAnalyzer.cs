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
public sealed class UnintendedEnumPatternMatchingAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeIsExpression,
            SyntaxKind.IsExpression);
    }

    private static void AnalyzeIsExpression(SyntaxNodeAnalysisContext context)
    {
        var isExpression = (BinaryExpressionSyntax)context.Node;

        if (!IsEnumType(context.SemanticModel.GetTypeInfo(
            isExpression.Left,
            context.CancellationToken).Type))
        {
            return;
        }

        AnalyzeTypeSyntax(context, isExpression.Right);
    }

    private static void AnalyzeTypeSyntax(
        SyntaxNodeAnalysisContext context,
        SyntaxNode typeSyntax)
    {
        var symbol = context.SemanticModel.GetSymbolInfo(
            typeSyntax,
            context.CancellationToken).Symbol as INamedTypeSymbol;

        if (symbol?.ToDisplayString() != "System.Enum")
        {
            return;
        }

        var location = typeSyntax.GetLocation();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0034(location));
        }
    }

    private static bool IsEnumType(ITypeSymbol? type)
    {
        if (type is INamedTypeSymbol
            {
                OriginalDefinition.SpecialType: SpecialType.System_Nullable_T,
                TypeArguments: [var underlyingType],
            })
        {
            return IsEnumType(underlyingType);
        }

        return type is INamedTypeSymbol { TypeKind: TypeKind.Enum };
    }
}

