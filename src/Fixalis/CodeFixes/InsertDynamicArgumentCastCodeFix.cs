// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers.DiagnosticHelpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

/// <summary>
/// Inserts an explicit cast to the parameter type expected by the single
/// overload the dynamic call site can bind to. The cast restores static
/// evaluation of the whole invocation.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InsertDynamicArgumentCastCodeFix))]
public sealed class InsertDynamicArgumentCastCodeFix
    : CodeFixProvider
{
    public const string Title = "Insert a cast to the expected parameter type";
    public const string EquivalenceKey = nameof(InsertDynamicArgumentCastCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0028"];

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
            var expression = node as ExpressionSyntax ?? node.FirstAncestorOrSelf<ExpressionSyntax>();
            if (expression is null || !TryGetArgumentIndex(expression, out var invocationSyntax, out int index))
            {
                continue;
            }

            // The shared-contract form of FXL0028 reports the dynamic member
            // access itself, which is not an argument of a dynamic invocation.
            if (semanticModel.GetOperation(invocationSyntax, context.CancellationToken)
                is not IDynamicInvocationOperation invocation)
            {
                continue;
            }

            var parameter = DynamicInvocationArgumentHelpers.ResolveParameter(
                invocation,
                index,
                semanticModel,
                context.CancellationToken);
            if (parameter is null)
            {
                continue;
            }

            string parameterTypeName = parameter.Type.ToMinimalDisplayString(
                semanticModel,
                expression.SpanStart);

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => InsertCastAsync(
                        context.Document,
                        expression,
                        parameterTypeName,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static bool TryGetArgumentIndex(
        ExpressionSyntax expression,
        out InvocationExpressionSyntax invocationSyntax,
        out int index)
    {
        invocationSyntax = null!;
        index = -1;

        if (expression.Parent is not ArgumentSyntax argument
            || argument.Parent is not ArgumentListSyntax argumentList
            || argumentList.Parent is not InvocationExpressionSyntax invocation)
        {
            return false;
        }

        invocationSyntax = invocation;
        index = argumentList.Arguments.IndexOf(argument);
        return index >= 0;
    }

    private static async Task<Document> InsertCastAsync(
        Document document,
        ExpressionSyntax expression,
        string parameterTypeName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var castType = SyntaxFactory.ParseTypeName(parameterTypeName);
        var operand = expression.Kind() is SyntaxKind.IdentifierName
            or SyntaxKind.SimpleMemberAccessExpression
            or SyntaxKind.InvocationExpression
            or SyntaxKind.ElementAccessExpression
            or SyntaxKind.ParenthesizedExpression
            ? expression.WithoutTrivia()
            : SyntaxFactory.ParenthesizedExpression(expression.WithoutTrivia());

        var replacement = SyntaxFactory.CastExpression(castType, operand)
            .WithTriviaFrom(expression);

        var newRoot = root.ReplaceNode(expression, replacement);
        return document.WithSyntaxRoot(newRoot);
    }
}

