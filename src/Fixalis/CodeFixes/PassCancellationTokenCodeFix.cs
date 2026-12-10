// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

/// <summary>
/// Replaces a <c>default</c> CancellationToken argument with an accessible
/// token from the containing method or type. Which token is correct depends on
/// the application's cancellation design, so the action is labelled semantic
/// safety unproven.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PassCancellationTokenCodeFix))]
public sealed class PassCancellationTokenCodeFix
    : CodeFixProvider
{
    public const string Title = "Pass the accessible cancellation token (semantic safety unproven)";
    public const string EquivalenceKey = nameof(PassCancellationTokenCodeFix);

    private const string CancellationTokenFullName = "System.Threading.CancellationToken";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0020"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root is null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken);
        if (semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var argumentSyntax = node.FirstAncestorOrSelf<ArgumentSyntax>();
            if (argumentSyntax is null
                || semanticModel.GetOperation(argumentSyntax, context.CancellationToken)
                    is not IArgumentOperation argument
                || argument.Parameter?.Type.ToDisplayString() != CancellationTokenFullName
                || !IsDefaultToken(argument))
            {
                continue;
            }

            string? tokenName = FindAccessibleTokenName(
                semanticModel,
                argumentSyntax.SpanStart,
                context.CancellationToken);
            if (tokenName is null)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => ReplaceAsync(
                        context.Document,
                        argumentSyntax,
                        tokenName,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static bool IsDefaultToken(IArgumentOperation argument)
    {
        IOperation value = argument.Value;
        while (value is IConversionOperation conversion)
        {
            value = conversion.Operand;
        }

        return value is IDefaultValueOperation;
    }

    private static string? FindAccessibleTokenName(
        SemanticModel semanticModel,
        int position,
        CancellationToken cancellationToken)
    {
        var containingSymbol = semanticModel.GetEnclosingSymbol(position, cancellationToken)!;

        if (containingSymbol is IMethodSymbol method)
        {
            foreach (var parameter in method.Parameters)
            {
                if (IsCancellationToken(parameter.Type))
                {
                    return parameter.Name;
                }
            }
        }

        var containingType = containingSymbol.ContainingType!;

        foreach (var member in containingType.GetMembers())
        {
            if (member is IFieldSymbol field
                && !field.IsImplicitlyDeclared
                && IsCancellationToken(field.Type))
            {
                if (field.IsStatic || !containingSymbol.IsStatic)
                {
                    return field.Name;
                }
            }

            if (member is IPropertySymbol property && IsCancellationToken(property.Type))
            {
                if (property.IsStatic || !containingSymbol.IsStatic)
                {
                    return property.Name;
                }
            }
        }

        return null;
    }

    private static bool IsCancellationToken(ITypeSymbol type)
    {
        return type.ToDisplayString() == CancellationTokenFullName;
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        ArgumentSyntax argument,
        string tokenName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var replacement = SyntaxFactory.IdentifierName(tokenName)
            .WithTriviaFrom(argument.Expression);
        var newRoot = root.ReplaceNode(argument.Expression, replacement);
        return document.WithSyntaxRoot(newRoot);
    }
}

