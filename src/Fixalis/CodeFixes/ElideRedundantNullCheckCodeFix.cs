// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Globalization;

namespace Fixalis.CodeFixes;

// FXL0018 says the null check against a non-nullable symbol is redundant. When
// the check is a positive guard ('if (x != null)' with no else), the guarded
// body runs unconditionally, so this fix lifts the guarded statements out of
// their block into the containing block, dedented one level and carrying their
// comments and layout. A negative guard, an else branch and an expression-level
// comparison offer no action, because removing those changes behaviour instead
// of eliding a check.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ElideRedundantNullCheckCodeFix))]
public sealed class ElideRedundantNullCheckCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(ElideRedundantNullCheckCodeFix);

    public const string TitleFormat = "Elide the redundant null check on '{0}'";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0018"];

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
            if (FindPositiveGuard(root, diagnostic.Location.SourceSpan)
                is not { } guard)
            {
                continue;
            }

            string title = string.Format(
                CultureInfo.InvariantCulture,
                TitleFormat,
                guard.Name);

            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    cancellationToken => ApplyAsync(
                        context.Document,
                        guard.IfStatement.Span,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static PositiveGuard? FindPositiveGuard(SyntaxNode root, TextSpan span)
    {
        var binary = root
            .FindNode(span, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<BinaryExpressionSyntax>();

        if (binary is null || !binary.IsKind(SyntaxKind.NotEqualsExpression))
        {
            return null;
        }

        ExpressionSyntax checkedExpression;

        if (binary.Right.IsKind(SyntaxKind.NullLiteralExpression))
        {
            checkedExpression = binary.Left;
        }
        else if (binary.Left.IsKind(SyntaxKind.NullLiteralExpression))
        {
            checkedExpression = binary.Right;
        }
        else
        {
            return null;
        }

        ExpressionSyntax condition = binary;
        if (condition.Parent is ParenthesizedExpressionSyntax parenthesized)
        {
            condition = parenthesized;
        }

        if (condition.Parent is not IfStatementSyntax { Else: null } ifStatement
            || ifStatement.Condition != condition)
        {
            return null;
        }

        return new PositiveGuard(ifStatement, checkedExpression.ToString());
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        TextSpan ifStatementSpan,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var ifStatement = root
            .FindNode(ifStatementSpan, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<IfStatementSyntax>();

        if (ifStatement is null)
        {
            return document;
        }

        // The guarded statements move into the containing block, dedented one
        // level, so the redundant check disappears without leaving an extra
        // '{ ... }' behind. A guard whose statement is not a block, or whose
        // parent is not a block, keeps the older replace-with-the-statement
        // behaviour: there is no list of statements to lift into.
        if (ifStatement.Statement is BlockSyntax guarded
            && ifStatement.Parent is BlockSyntax container)
        {
            var text = await document.GetTextAsync(cancellationToken);
            var lifted = LiftStatements(text, ifStatement, guarded);

            int index = IndexOf(container, ifStatement);
            if (index >= 0)
            {
                var statements = container.Statements
                    .RemoveAt(index)
                    .InsertRange(index, lifted);

                return document.WithSyntaxRoot(
                    root.ReplaceNode(container, container.WithStatements(statements)));
            }
        }

        StatementSyntax replacement = ifStatement.Statement
            .WithLeadingTrivia(ifStatement.GetLeadingTrivia())
            .WithTrailingTrivia(ifStatement.GetTrailingTrivia());

        return document.WithSyntaxRoot(root.ReplaceNode(ifStatement, replacement));
    }

    // The guarded block's statements, dedented by the difference between the
    // block's own indentation and the guard's. Comments attached to a statement
    // move with it, the guard's leading trivia supplies the lifted statement's
    // indentation, and a comment before the guarded block's closing brace is
    // carried onto the last lifted statement instead of being dropped with the
    // brace.
    private static List<StatementSyntax> LiftStatements(
        SourceText text,
        IfStatementSyntax ifStatement,
        BlockSyntax guarded)
    {
        int delta = GetIndentDelta(text, ifStatement, guarded);
        var lifted = new List<StatementSyntax>(guarded.Statements.Count);

        for (int i = 0; i < guarded.Statements.Count; i++)
        {
            var statement = guarded.Statements[i];
            var leading = Dedent(statement.GetLeadingTrivia(), delta);

            if (i == 0)
            {
                // The guard's leading trivia already ends with the indentation
                // the lifted statement sits at, so only the first line's
                // indentation is dropped from the guarded statement's trivia;
                // any comment before it is kept.
                leading = ifStatement.GetLeadingTrivia()
                    .AddRange(DropLeadingIndentation(leading));
            }

            lifted.Add(statement.WithLeadingTrivia(leading));
        }

        if (lifted.Count > 0)
        {
            var carried = Dedent(guarded.CloseBraceToken.LeadingTrivia, delta);
            int end = carried.Count;
            while (end > 0 && carried[end - 1].IsKind(SyntaxKind.WhitespaceTrivia))
            {
                end--;
            }

            var trailingComments = carried
                .Take(end)
                .Where(static trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
                    || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                .ToList();

            if (trailingComments.Count > 0)
            {
                var last = lifted[^1];
                var trailing = last.GetTrailingTrivia();
                if (trailing.Count == 0
                    || !trailing[^1].IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    trailing = trailing.Add(
                        SyntaxFactory.EndOfLine(LineEnding(text)));
                }

                lifted[^1] = last.WithTrailingTrivia(
                    trailing.AddRange(SyntaxFactory.TriviaList(carried.Take(end))));
            }
        }

        return lifted;
    }

    private static int GetIndentDelta(
        SourceText text,
        IfStatementSyntax ifStatement,
        BlockSyntax guarded)
    {
        if (guarded.Statements.Count == 0)
        {
            return 0;
        }

        string guardIndentation = GetIndentation(text, ifStatement.SpanStart);
        string bodyIndentation = GetIndentation(
            text,
            guarded.Statements[0].SpanStart);

        int delta = bodyIndentation.Length - guardIndentation.Length;
        return delta > 0 ? delta : 0;
    }

    private static string GetIndentation(SourceText text, int position)
    {
        var line = text.Lines.GetLineFromPosition(position);
        string before = text.ToString(TextSpan.FromBounds(line.Start, position));

        return before.Trim().Length == 0 ? before : string.Empty;
    }

    // Removes the first `delta` characters of every line's leading indentation.
    private static SyntaxTriviaList Dedent(SyntaxTriviaList trivia, int delta)
    {
        if (delta <= 0 || trivia.Count == 0)
        {
            return trivia;
        }

        var result = new List<SyntaxTrivia>(trivia.Count);
        bool atLineStart = true;

        foreach (var triviaItem in trivia)
        {
            if (atLineStart && triviaItem.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                string whitespace = triviaItem.ToString();
                int remove = Math.Min(delta, whitespace.Length);
                string remaining = whitespace[remove..];

                if (remaining.Length > 0)
                {
                    result.Add(SyntaxFactory.Whitespace(remaining));
                }

                atLineStart = false;
                continue;
            }

            result.Add(triviaItem);
            atLineStart = triviaItem.IsKind(SyntaxKind.EndOfLineTrivia);
        }

        return SyntaxFactory.TriviaList(result);
    }

    private static SyntaxTriviaList DropLeadingIndentation(SyntaxTriviaList trivia)
    {
        int start = 0;
        while (start < trivia.Count
            && trivia[start].IsKind(SyntaxKind.WhitespaceTrivia))
        {
            start++;
        }

        return start == 0
            ? trivia
            : SyntaxFactory.TriviaList(trivia.Skip(start));
    }

    private static int IndexOf(BlockSyntax container, IfStatementSyntax statement)
    {
        for (int i = 0; i < container.Statements.Count; i++)
        {
            if (ReferenceEquals(container.Statements[i], statement))
            {
                return i;
            }
        }

        return -1;
    }

    private static string LineEnding(SourceText text)
    {
        return text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";
    }

    private readonly record struct PositiveGuard(
        IfStatementSyntax IfStatement,
        string Name);
}

