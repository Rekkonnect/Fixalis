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
/// Reports a <c>required</c> field or auto-property with an initializer. The
/// consumer must supply the value, so the initializer is redundant: it runs
/// inside the constructor and is replaced by the required assignment.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class RequiredMemberRedundantInitializerAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeProperty,
            SyntaxKind.PropertyDeclaration);

        context.RegisterSyntaxNodeAction(
            AnalyzeField,
            SyntaxKind.FieldDeclaration);
    }

    private static void AnalyzeProperty(SyntaxNodeAnalysisContext context)
    {
        var property = (PropertyDeclarationSyntax)context.Node;

        if (!property.Modifiers.Any(SyntaxKind.RequiredKeyword)
            || property.Initializer is not { Value: var value })
        {
            return;
        }

        ReportRedundantInitializer(context, property, value);
    }

    private static void AnalyzeField(SyntaxNodeAnalysisContext context)
    {
        var field = (FieldDeclarationSyntax)context.Node;

        if (!field.Modifiers.Any(SyntaxKind.RequiredKeyword))
        {
            return;
        }

        foreach (var declarator in field.Declaration.Variables)
        {
            if (declarator.Initializer is not { Value: var value })
            {
                continue;
            }

            ReportRedundantInitializer(context, declarator, value);
        }
    }

    private static void ReportRedundantInitializer(
        SyntaxNodeAnalysisContext context,
        SyntaxNode declaration,
        ExpressionSyntax value)
    {
        var symbol = context.SemanticModel.GetDeclaredSymbol(
            declaration, context.CancellationToken);

        if (symbol is null)
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0108(
                value.GetLocation(),
                symbol.Name));
    }
}

