// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Fixalis.CodeRefactorings;

/// <summary>
/// Text edits the two declaration-move refactorings share: the indentation of a
/// node's line, a re-indentation between two depths, and the removal range that
/// takes the blank line a declaration leaves behind.
/// </summary>
internal static class DeclarationMoveHelpers
{
    public static string NewLine(SourceText text)
    {
        return text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";
    }

    public static string? LeadingWhitespace(SourceText text, SyntaxNode node)
    {
        var line = text.Lines.GetLineFromPosition(node.SpanStart);
        int offset = node.SpanStart - line.Start;
        string prefix = line.ToString()[..offset];
        return prefix.All(static character => character is ' ' or '\t')
            ? prefix
            : null;
    }

    /// <summary>
    /// Replaces the source indentation of every line with the target one. A line
    /// that is not indented as deep as the source keeps its own text, so a
    /// multi-line string literal is never re-indented.
    /// </summary>
    public static string Reindent(
        string text,
        string sourceIndentation,
        string targetIndentation,
        string newLine)
    {
        string[] lines = text
            .Replace("\r\n", "\n")
            .Split('\n');

        for (int index = 1; index < lines.Length; index++)
        {
            if (sourceIndentation.Length > 0
                && lines[index].StartsWith(sourceIndentation, StringComparison.Ordinal))
            {
                lines[index] = targetIndentation + lines[index][sourceIndentation.Length..];
            }
        }

        return string.Join(newLine, lines);
    }

    /// <summary>
    /// The end of the declaration's line plus one following blank line, so the
    /// member list closes up instead of leaving a gap behind.
    /// </summary>
    public static int SkipTrailingBlankLine(SourceText text, int position)
    {
        int probe = position;
        while (probe < text.Length && text[probe] is ' ' or '\t')
        {
            probe++;
        }

        if (probe < text.Length
            && text[probe] == '\r'
            && probe + 1 < text.Length
            && text[probe + 1] == '\n')
        {
            return probe + 2;
        }

        return probe < text.Length && text[probe] == '\n' ? probe + 1 : position;
    }

    /// <summary>
    /// The only reference to the symbol in the document, as an invocation. A
    /// second reference, a method group conversion or no reference at all makes
    /// a move unsafe, so the caller gets null.
    /// </summary>
    public static InvocationExpressionSyntax? FindSingleInvocation(
        SyntaxNode documentRoot,
        ISymbol symbol,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        InvocationExpressionSyntax? invocation = null;

        foreach (var node in documentRoot.DescendantNodes())
        {
            ExpressionSyntax? expression = node switch
            {
                IdentifierNameSyntax identifier => identifier,
                MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access => access,
                _ => null,
            };

            if (expression is null)
            {
                continue;
            }

            string name = expression switch
            {
                IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
                MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
                _ => string.Empty,
            };

            if (name != symbol.Name)
            {
                continue;
            }

            if (semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol is not { } bound
                || !SymbolEqualityComparer.Default.Equals(bound, symbol))
            {
                continue;
            }

            if (expression.Parent is not InvocationExpressionSyntax call
                || call.Expression != expression
                || invocation is not null)
            {
                return null;
            }

            invocation = call;
        }

        return invocation;
    }
}

