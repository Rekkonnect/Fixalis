// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

/// <summary>
/// Converts an equality comparison against <see langword="null"/> into the
/// equivalent <c>is null</c> or <c>is not null</c> pattern. The analyzer only
/// reports reference types, and it marks the overloaded operator case with a
/// dedicated message; the rewrite always replaces the comparison with a direct
/// null check.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PreferIsNullCodeFix))]
public sealed class PreferIsNullCodeFix
    : CodeFixProvider
{
    public const string Title = "Use 'is null'";
    public const string NotNullTitle = "Use 'is not null'";
    public const string EquivalenceKey = nameof(PreferIsNullCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0019"];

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

            if (binary is null)
            {
                continue;
            }

            bool isNull = binary.IsKind(SyntaxKind.EqualsExpression);
            string title = isNull ? Title : NotNullTitle;

            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    cancellationToken => ConvertAsync(
                        context.Document,
                        binary,
                        isNull,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Document> ConvertAsync(
        Document document,
        BinaryExpressionSyntax binary,
        bool isNull,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var target = GetTarget(binary);
        if (target is null)
        {
            return document;
        }

        var constantPattern = SyntaxFactory.ConstantPattern(
            SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression));

        PatternSyntax pattern = isNull
            ? constantPattern
            : SyntaxFactory.UnaryPattern(
                SyntaxFactory.Token(SyntaxKind.NotKeyword)
                    .WithTrailingTrivia(SyntaxFactory.Space),
                constantPattern);

        ExpressionSyntax operand = NeedsParentheses(target)
            ? SyntaxFactory.ParenthesizedExpression(target.WithoutTrivia())
            : target.WithoutTrivia();

        var replacement = SyntaxFactory.IsPatternExpression(operand, pattern)
            .WithTriviaFrom(binary);

        var newRoot = root.ReplaceNode(binary, replacement);
        return document.WithSyntaxRoot(newRoot);
    }

    private static ExpressionSyntax? GetTarget(BinaryExpressionSyntax binary)
    {
        if (IsNullLiteral(binary.Left))
        {
            return binary.Right;
        }

        if (IsNullLiteral(binary.Right))
        {
            return binary.Left;
        }

        return null;
    }

    private static bool IsNullLiteral(ExpressionSyntax expression)
    {
        return expression.IsKind(SyntaxKind.NullLiteralExpression);
    }

    private static bool NeedsParentheses(ExpressionSyntax expression)
    {
        return expression.Kind() is not (
            SyntaxKind.IdentifierName
            or SyntaxKind.GenericName
            or SyntaxKind.SimpleMemberAccessExpression
            or SyntaxKind.PointerMemberAccessExpression
            or SyntaxKind.InvocationExpression
            or SyntaxKind.ElementAccessExpression
            or SyntaxKind.ParenthesizedExpression
            or SyntaxKind.ThisExpression
            or SyntaxKind.BaseExpression
            or SyntaxKind.ObjectCreationExpression
            or SyntaxKind.ImplicitObjectCreationExpression
            or SyntaxKind.ArrayCreationExpression
            or SyntaxKind.ImplicitArrayCreationExpression
            or SyntaxKind.DefaultExpression
            or SyntaxKind.TypeOfExpression
            or SyntaxKind.CheckedExpression
            or SyntaxKind.UncheckedExpression
            or SyntaxKind.ConditionalAccessExpression
            or SyntaxKind.CastExpression
            or SyntaxKind.IsPatternExpression);
    }
}

