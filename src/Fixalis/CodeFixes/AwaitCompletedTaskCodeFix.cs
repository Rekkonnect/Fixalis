// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

// FXL0105 says the awaited task is already complete, so the await never yields.
// A bare 'await Task.CompletedTask;' statement disappears; an awaited
// 'Task.FromResult(value)' anywhere becomes 'value', which is what the await
// produced. Dropping the 'async' modifier afterwards is a separate fix (CS1998),
// which keeps each step reviewable.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AwaitCompletedTaskCodeFix))]
public sealed class AwaitCompletedTaskCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(AwaitCompletedTaskCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0105"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var awaitExpression = root
                .FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
                .FirstAncestorOrSelf<AwaitExpressionSyntax>();

            if (awaitExpression is null)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Remove the redundant await",
                    cancellationToken => ApplyAsync(
                        context.Document,
                        awaitExpression.Span,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        TextSpan awaitSpan,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        var text = await document.GetTextAsync(cancellationToken);

        if (root is null)
        {
            return document;
        }

        var awaitExpression = root
            .FindNode(awaitSpan, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<AwaitExpressionSyntax>();

        if (awaitExpression is null)
        {
            return document;
        }

        if (GetFromResultValue(awaitExpression.Expression) is { } value)
        {
            return document.WithText(
                text.WithChanges(new TextChange(
                    awaitExpression.Span,
                    RenderValue(value))));
        }

        if (awaitExpression.Parent is not ExpressionStatementSyntax statement)
        {
            return document;
        }

        var statementLine = text.Lines.GetLineFromPosition(statement.SpanStart);
        string beforeOnLine = text.ToString(
            TextSpan.FromBounds(statementLine.Start, statement.SpanStart));

        // The line can be deleted only when the statement is a block member and
        // nothing else shares its line. An unbraced 'if' body has its own line
        // but no block, and deleting it would leave the 'if' without a body.
        if (statement.Parent is not BlockSyntax || beforeOnLine.Trim().Length > 0)
        {
            return document.WithText(
                text.WithChanges(new TextChange(statement.Span, "{ }")));
        }

        var lastLine = text.Lines.GetLineFromPosition(statement.Span.End);
        var removalSpan = TextSpan.FromBounds(
            statementLine.Start,
            lastLine.SpanIncludingLineBreak.End);

        return document.WithText(
            text.WithChanges(new TextChange(removalSpan, string.Empty)));
    }

    private static ExpressionSyntax? GetFromResultValue(ExpressionSyntax expression)
    {
        var target = expression;

        if (target is InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax configureAwait,
            }
            && configureAwait.Name.Identifier.ValueText == "ConfigureAwait")
        {
            target = configureAwait.Expression;
        }

        if (target is InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax fromResult,
                ArgumentList.Arguments: [{ Expression: var value }],
            }
            && fromResult.Name.Identifier.ValueText == "FromResult")
        {
            return value;
        }

        return null;
    }

    private static string RenderValue(ExpressionSyntax value)
    {
        // The await had unary precedence, so anything that binds looser keeps its
        // parentheses when the await disappears.
        string text = value.ToFullString().TrimEnd();

        if (BindsAtLeastAsTightlyAsUnary(value))
        {
            return text;
        }

        return $"({text})";
    }

    private static bool BindsAtLeastAsTightlyAsUnary(ExpressionSyntax expression)
    {
        return expression switch
        {
            IdentifierNameSyntax
                or GenericNameSyntax
                or LiteralExpressionSyntax
                or InvocationExpressionSyntax
                or MemberAccessExpressionSyntax
                or ElementAccessExpressionSyntax
                or ObjectCreationExpressionSyntax
                or ImplicitObjectCreationExpressionSyntax
                or ParenthesizedExpressionSyntax
                or DefaultExpressionSyntax
                or BaseExpressionSyntax
                or ThisExpressionSyntax
                or TypeOfExpressionSyntax
                or SizeOfExpressionSyntax => true,
            _ => false,
        };
    }
}

