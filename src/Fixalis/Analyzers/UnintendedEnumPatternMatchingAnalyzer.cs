// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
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

        context.RegisterSyntaxNodeAction(
            AnalyzeIsPatternExpression,
            SyntaxKind.IsPatternExpression);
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

    /// <summary>
    /// Property patterns test an enum-typed member, and the subpattern may name
    /// the <see cref="System.Enum"/> type instead of one of its members. That
    /// type pattern imposes no restriction, so it is the same mistake as
    /// <c>enumValue is Enum</c>, only further inside the pattern.
    /// </summary>
    private static void AnalyzeIsPatternExpression(SyntaxNodeAnalysisContext context)
    {
        var isPattern = (IsPatternExpressionSyntax)context.Node;

        var inputType = context.SemanticModel.GetTypeInfo(
            isPattern.Expression,
            context.CancellationToken).Type;

        AnalyzePattern(context, isPattern.Pattern, inputType);
    }

    private static void AnalyzePattern(
        SyntaxNodeAnalysisContext context,
        PatternSyntax pattern,
        ITypeSymbol? inputType)
    {
        if (pattern is ConstantPatternSyntax constantPattern)
        {
            // A bare `Enum` is parsed as a constant pattern, but it binds to the
            // System.Enum type and therefore acts as a type pattern. A real enum
            // member such as `TypeKind.Enum` binds to a field and stays silent.
            if (IsEnumType(inputType))
            {
                AnalyzeTypeSyntax(context, constantPattern.Expression);
            }

            return;
        }

        if (pattern is not RecursivePatternSyntax
            {
                PropertyPatternClause: { } propertyPatternClause,
            })
        {
            return;
        }

        foreach (SubpatternSyntax subpattern in propertyPatternClause.Subpatterns)
        {
            ITypeSymbol? memberType = GetSubpatternMemberType(context, subpattern);
            AnalyzePattern(context, subpattern.Pattern, memberType);
        }
    }

    private static ITypeSymbol? GetSubpatternMemberType(
        SyntaxNodeAnalysisContext context,
        SubpatternSyntax subpattern)
    {
        ExpressionSyntax? memberExpression = subpattern.ExpressionColon?.Expression;

        if (memberExpression is null)
        {
            return null;
        }

        return context.SemanticModel.GetSymbolInfo(
            memberExpression,
            context.CancellationToken).Symbol switch
        {
            IPropertySymbol property => property.Type,
            IFieldSymbol field => field.Type,
            _ => null,
        };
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

