// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Composition;
using System.Globalization;

namespace Fixalis.CodeFixes;

/// <summary>
/// Moves a local function declaration to the start of the innermost block that
/// contains every reference to it.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MoveLocalFunctionToInnerScopeCodeFix))]
public sealed class MoveLocalFunctionToInnerScopeCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(MoveLocalFunctionToInnerScopeCodeFix);

    public const string TitleFormat = "Move '{0}' into the inner block";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0103"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var localFunction = root?
            .FindNode(context.Span)
            .FirstAncestorOrSelf<LocalFunctionStatementSyntax>();

        if (localFunction?.Parent is not BlockSyntax body
            || body.Parent is not MethodDeclarationSyntax method)
        {
            return;
        }

        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        if (semanticModel is null
            || LocalFunctionScopeAnalyzer.FindMoveTarget(
                localFunction, method, semanticModel, context.CancellationToken)
                is null)
        {
            return;
        }

        string title = string.Format(
            CultureInfo.InvariantCulture,
            TitleFormat,
            localFunction.Identifier.ValueText);

        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken => MoveAsync(
                    context.Document, method, localFunction, semanticModel, cancellationToken),
                EquivalenceKey),
            context.Diagnostics);
    }

    private static async Task<Document> MoveAsync(
        Document document,
        MethodDeclarationSyntax method,
        LocalFunctionStatementSyntax localFunction,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var target = LocalFunctionScopeAnalyzer.FindMoveTarget(
            localFunction, method, semanticModel, cancellationToken);
        if (target is null)
        {
            return document;
        }

        var firstStatement = target.Statements.FirstOrDefault();
        if (firstStatement is null)
        {
            return document;
        }

        var text = await document.GetTextAsync(cancellationToken);
        string newLine = text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";

        SyntaxTrivia sourceIndentation = localFunction
            .GetLeadingTrivia()
            .LastOrDefault(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));
        SyntaxTrivia targetIndentation = firstStatement
            .GetLeadingTrivia()
            .LastOrDefault(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));

        string reindented = Reindent(
            localFunction.ToString(),
            sourceIndentation.ToString(),
            targetIndentation.ToString(),
            newLine);

        int insertionPosition = firstStatement.FullSpan.Start;
        int removalStart = localFunction.FullSpan.Start;
        int removalEnd = SkipTrailingBlankLine(text, localFunction.FullSpan.End);

        SourceText updated = text.WithChanges(
            new TextChange(
                TextSpan.FromBounds(removalStart, removalEnd),
                string.Empty));
        updated = updated.WithChanges(
            new TextChange(
                new TextSpan(
                    insertionPosition >= removalEnd
                        ? insertionPosition - (removalEnd - removalStart)
                        : insertionPosition,
                    0),
                targetIndentation.ToString() + reindented + newLine));

        return document.WithText(updated);
    }

    private static int SkipTrailingBlankLine(SourceText text, int position)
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

    private static string Reindent(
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
}

