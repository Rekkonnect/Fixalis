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
            AnalyzeTypePattern,
            SyntaxKind.TypePattern);
        context.RegisterSyntaxNodeAction(
            AnalyzeIsExpression,
            SyntaxKind.IsExpression);
    }

    private void AnalyzeTypePattern(SyntaxNodeAnalysisContext context)
    {
        var typePattern = (TypePatternSyntax)context.Node;
        AnalyzeType(context, typePattern.Type);
    }

    private void AnalyzeIsExpression(SyntaxNodeAnalysisContext context)
    {
        // `value is Enum` is parsed as a binary is-expression, not as a type
        // pattern, so it must be analyzed separately.
        var isExpression = (BinaryExpressionSyntax)context.Node;
        AnalyzeType(context, isExpression.Right);
    }

    private static void AnalyzeType(SyntaxNodeAnalysisContext context, ExpressionSyntax typeSyntax)
    {
        if (typeSyntax is not IdentifierNameSyntax identifier)
        {
            return;
        }

        var identifierText = identifier.Identifier.Text;

        if (identifierText is not "Enum" and not "Delegate" and not "Array" and not "MulticastDelegate" and not "ValueType" and not "Object" and not "Type")
        {
            return;
        }

        var symbolInfo = context.SemanticModel.GetSymbolInfo(typeSyntax, context.CancellationToken);
        var symbol = symbolInfo.Symbol;

        if (symbol is null)
        {
            return;
        }

        // System.Object is displayed as the "object" keyword, so it is
        // identified through its special type instead of its display name.
        if (symbol is INamedTypeSymbol namedType &&
            (namedType.SpecialType is SpecialType.System_Object
                || namedType.ToDisplayString() is "System.Enum"
                    or "System.Delegate"
                    or "System.Array"
                    or "System.MulticastDelegate"
                    or "System.ValueType"
                    or "System.Type"))
        {
            var location = typeSyntax.GetLocation();
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0034(location));
        }
    }
}

