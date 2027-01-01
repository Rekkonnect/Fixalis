// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports a <c>static readonly</c> field of a disposable type that is
/// initialized eagerly, whether through an object creation, a factory call or a
/// fetch from another field, property or member. The instance lives as long as
/// the type does, so it is never disposed, and its construction blocks the type
/// initializer. Only a genuinely non-instance initializer (no initializer, or an
/// explicit <c>null</c>/<c>default</c>) stays silent.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class StaticDisposableFieldAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeField,
            SyntaxKind.FieldDeclaration);
    }

    private static void AnalyzeField(SyntaxNodeAnalysisContext context)
    {
        var field = (FieldDeclarationSyntax)context.Node;
        if (!field.Modifiers.Any(SyntaxKind.StaticKeyword)
            || !field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
        {
            return;
        }

        foreach (var variable in field.Declaration.Variables)
        {
            var initializer = variable.Initializer?.Value;
            if (initializer is null || IsNullOrDefault(initializer))
            {
                // No initializer, or one that assigns genuinely no instance,
                // leaves nothing to dispose or make lazy.
                continue;
            }

            if (context.SemanticModel.GetDeclaredSymbol(variable, context.CancellationToken)
                    is not IFieldSymbol fieldSymbol
                || !ImplementsDisposable(fieldSymbol.Type))
            {
                continue;
            }

            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0104(
                    variable.Identifier.GetLocation(),
                    fieldSymbol.Name,
                    fieldSymbol.Type.ToMinimalDisplayString(
                        context.SemanticModel,
                        variable.SpanStart)));
        }
    }

    private static bool ImplementsDisposable(ITypeSymbol type)
    {
        // A field typed as IDisposable itself has no interface in AllInterfaces,
        // so the declared type is checked as well as the interfaces it derives
        // from or implements.
        return type.ToDisplayString() == "System.IDisposable"
            || type.AllInterfaces.Any(static implemented =>
                implemented.ToDisplayString() == "System.IDisposable");
    }

    private static bool IsNullOrDefault(ExpressionSyntax expression)
    {
        while (expression is PostfixUnaryExpressionSyntax postfix
            && postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression))
        {
            expression = postfix.Operand;
        }

        return expression switch
        {
            LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.NullLiteralExpression)
                || literal.IsKind(SyntaxKind.DefaultLiteralExpression),
            DefaultExpressionSyntax => true,
            _ => false,
        };
    }
}

