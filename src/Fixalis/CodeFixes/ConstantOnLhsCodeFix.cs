// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

/// <summary>
/// Swaps a comparison so the constant moves to the right-hand side, flipping
/// relational operators so the comparison keeps its meaning.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ConstantOnLhsCodeFix))]
public sealed class ConstantOnLhsCodeFix
    : CodeFixProvider
{
    public const string Title = "Move the constant to the right-hand side";
    public const string EquivalenceKey = nameof(ConstantOnLhsCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0035"];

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
            var binary = root.FindNode(diagnostic.Location.SourceSpan)
                .FirstAncestorOrSelf<BinaryExpressionSyntax>();

            if (binary is null || !TryGetFlippedOperator(binary.Kind(), out var flipped))
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => SwapAsync(
                        context.Document,
                        binary,
                        flipped,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Document> SwapAsync(
        Document document,
        BinaryExpressionSyntax binary,
        SyntaxKind flippedKind,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var left = binary.Left.WithoutTrivia();
        var right = binary.Right.WithoutTrivia();
        var operatorToken = CreateOperatorToken(
            GetOperatorToken(flippedKind),
            binary.OperatorToken);

        var replacement = SyntaxFactory.BinaryExpression(
                flippedKind,
                right,
                operatorToken,
                left)
            .WithTriviaFrom(binary);

        var newRoot = root.ReplaceNode(binary, replacement);
        return document.WithSyntaxRoot(newRoot);
    }

    private static bool TryGetFlippedOperator(SyntaxKind kind, out SyntaxKind flipped)
    {
        flipped = kind switch
        {
            SyntaxKind.EqualsExpression => SyntaxKind.EqualsExpression,
            SyntaxKind.NotEqualsExpression => SyntaxKind.NotEqualsExpression,
            SyntaxKind.LessThanExpression => SyntaxKind.GreaterThanExpression,
            SyntaxKind.LessThanOrEqualExpression => SyntaxKind.GreaterThanOrEqualExpression,
            SyntaxKind.GreaterThanExpression => SyntaxKind.LessThanExpression,
            SyntaxKind.GreaterThanOrEqualExpression => SyntaxKind.LessThanOrEqualExpression,
            _ => SyntaxKind.None,
        };

        return flipped != SyntaxKind.None;
    }

    private static SyntaxKind GetOperatorToken(SyntaxKind expressionKind)
    {
        return expressionKind switch
        {
            SyntaxKind.EqualsExpression => SyntaxKind.EqualsEqualsToken,
            SyntaxKind.NotEqualsExpression => SyntaxKind.ExclamationEqualsToken,
            SyntaxKind.LessThanExpression => SyntaxKind.LessThanToken,
            SyntaxKind.LessThanOrEqualExpression => SyntaxKind.LessThanEqualsToken,
            SyntaxKind.GreaterThanExpression => SyntaxKind.GreaterThanToken,
            SyntaxKind.GreaterThanOrEqualExpression => SyntaxKind.GreaterThanEqualsToken,
            _ => SyntaxKind.None,
        };
    }

    private static SyntaxToken CreateOperatorToken(
        SyntaxKind kind,
        SyntaxToken original)
    {
        var leading = original.LeadingTrivia;
        var trailing = original.TrailingTrivia;

        return SyntaxFactory.Token(kind)
            .WithLeadingTrivia(leading.Count > 0
                ? leading
                : [SyntaxFactory.Space])
            .WithTrailingTrivia(trailing.Count > 0
                ? trailing
                : [SyntaxFactory.Space]);
    }
}

