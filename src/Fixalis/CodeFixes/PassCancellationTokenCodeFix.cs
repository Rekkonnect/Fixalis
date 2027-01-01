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
/// Replaces every explicit <c>default</c> CancellationToken argument in the
/// enclosing body with the single token that is reachable there. A token
/// reached through an instance is revealed as a local first, so the instance is
/// read once for every call site. Which token is correct depends on the
/// application's cancellation design, so the action is labelled semantic safety
/// unproven.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PassCancellationTokenCodeFix))]
public sealed class PassCancellationTokenCodeFix
    : CodeFixProvider
{
    public const string Title = "Pass the accessible cancellation token (semantic safety unproven)";
    public const string EquivalenceKey = nameof(PassCancellationTokenCodeFix);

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
                || argument.Parameter is null
                || !CancellationTokenDiscovery.IsCancellationTokenType(argument.Parameter.Type)
                || !IsDefaultToken(argument))
            {
                continue;
            }

            var candidate = CancellationTokenDiscovery.FindSingleCandidate(
                semanticModel,
                argumentSyntax.SpanStart,
                context.CancellationToken);
            if (candidate is null)
            {
                continue;
            }

            var arguments = CollectDefaultTokenArguments(
                semanticModel,
                argumentSyntax,
                candidate,
                context.CancellationToken);

            // One action fixes every explicit default argument of the body, so it
            // is only registered at the first of them. Registering one action per
            // argument would make the batch fixer merge overlapping rewrites.
            if (arguments.Count == 0 || arguments[0].SpanStart != argumentSyntax.SpanStart)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => ReplaceAsync(
                        context.Document,
                        arguments,
                        candidate,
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

    /// <summary>
    /// Collects the explicit default token arguments that live in the body of
    /// <paramref name="argument"/>. Bodies nested in that body, such as a lambda
    /// or a local function, are handled by their own action because the revealed
    /// local belongs to them.
    /// </summary>
    private static List<ArgumentSyntax> CollectDefaultTokenArguments(
        SemanticModel semanticModel,
        ArgumentSyntax argument,
        CancellationTokenCandidate candidate,
        CancellationToken cancellationToken)
    {
        var body = FindEnclosingBody(argument);
        if (body is null)
        {
            return candidate.RequiresReveal ? [] : [argument];
        }

        var arguments = new List<ArgumentSyntax>();

        foreach (var descendant in body.DescendantNodes().OfType<ArgumentSyntax>())
        {
            if (!ReferenceEquals(FindEnclosingBody(descendant), body))
            {
                continue;
            }

            if (semanticModel.GetOperation(descendant, cancellationToken) is not IArgumentOperation operation
                || operation.Parameter is null
                || !CancellationTokenDiscovery.IsCancellationTokenType(operation.Parameter.Type)
                || !IsDefaultToken(operation))
            {
                continue;
            }

            var descendantCandidate = CancellationTokenDiscovery.FindSingleCandidate(
                semanticModel,
                descendant.SpanStart,
                cancellationToken);
            if (descendantCandidate is null
                || descendantCandidate.AccessExpression != candidate.AccessExpression
                || (descendantCandidate.RequiresReveal && candidate.RequiresReveal
                    && descendantCandidate.LocalName != candidate.LocalName))
            {
                continue;
            }

            arguments.Add(descendant);
        }

        return arguments;
    }

    /// <summary>
    /// Finds the block that owns the argument. It is the body of the nearest
    /// method, accessor, local function or lambda that has one; an expression
    /// body has no block to reveal a local in.
    /// </summary>
    private static BlockSyntax? FindEnclosingBody(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                case BaseMethodDeclarationSyntax method:
                    return method.Body;

                case AccessorDeclarationSyntax accessor:
                    return accessor.Body;

                case LocalFunctionStatementSyntax localFunction:
                    return localFunction.Body;

                case AnonymousFunctionExpressionSyntax anonymousFunction:
                    return anonymousFunction.Block;

                case BasePropertyDeclarationSyntax:
                case GlobalStatementSyntax:
                    return null;
            }
        }

        return null;
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        IReadOnlyList<ArgumentSyntax> arguments,
        CancellationTokenCandidate candidate,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
        if (root is null || semanticModel is null)
        {
            return document;
        }

        var body = FindEnclosingBody(arguments[0]);
        string expression = candidate.AccessExpression;

        if (candidate.RequiresReveal)
        {
            if (body is null || body.Statements.Count == 0)
            {
                return document;
            }

            expression = CreateLocalName(semanticModel, arguments[0], candidate.LocalName);
        }

        var replacement = SyntaxFactory.IdentifierName(expression);

        if (body is not null)
        {
            var newBlock = body.ReplaceNodes(
                arguments,
                (original, _) => original.WithExpression(
                    replacement.WithTriviaFrom(original.Expression)));

            if (candidate.RequiresReveal)
            {
                newBlock = InsertLocalDeclaration(newBlock, expression, candidate.AccessExpression);
            }

            return document.WithSyntaxRoot(root.ReplaceNode(body, newBlock));
        }

        return document.WithSyntaxRoot(root.ReplaceNode(
            arguments[0],
            arguments[0].WithExpression(replacement.WithTriviaFrom(arguments[0].Expression))));
    }

    private static string CreateLocalName(
        SemanticModel semanticModel,
        ArgumentSyntax argument,
        string preferredName)
    {
        string name = preferredName;
        int index = 1;

        while (semanticModel.LookupSymbols(argument.SpanStart, name: name).Length > 0)
        {
            name = $"{preferredName}{index++}";
        }

        return name;
    }

    private static BlockSyntax InsertLocalDeclaration(
        BlockSyntax block,
        string localName,
        string accessExpression)
    {
        var firstStatement = block.Statements[0];
        var leadingTrivia = firstStatement.GetLeadingTrivia();
        var lineEnding = FindLineEnding(block, leadingTrivia);

        var declaration = SyntaxFactory.ParseStatement(
                $"var {localName} = {accessExpression};")
            .WithLeadingTrivia(leadingTrivia)
            .WithTrailingTrivia(lineEnding);

        var statements = block.Statements
            .Replace(firstStatement, firstStatement.WithLeadingTrivia(
                SyntaxFactory.TriviaList(GetIndentation(leadingTrivia))))
            .Insert(0, declaration);

        return block.WithStatements(statements);
    }

    /// <summary>
    /// Keeps only the whitespace run of the leading trivia, so the statement it
    /// is moved to does not gain the line break that opened the preceding line.
    /// </summary>
    private static List<SyntaxTrivia> GetIndentation(SyntaxTriviaList leadingTrivia)
    {
        var indentation = new List<SyntaxTrivia>();

        for (int i = leadingTrivia.Count - 1; i >= 0; i--)
        {
            if (!leadingTrivia[i].IsKind(SyntaxKind.WhitespaceTrivia))
            {
                break;
            }

            indentation.Insert(0, leadingTrivia[i]);
        }

        return indentation;
    }

    private static SyntaxTrivia FindLineEnding(
        BlockSyntax block,
        SyntaxTriviaList leadingTrivia)
    {
        // The newline that opens the first statement is trailing trivia of the
        // block's opening brace, not leading trivia of the statement. Check the
        // statement trivia (which may contain commented lines) first, then the
        // brace, then the document text, so the inserted line copies the source
        // file's line-ending style on every platform.
        var lineEnding = FindLineEnding(leadingTrivia);
        if (lineEnding is not null)
        {
            return lineEnding.Value;
        }

        lineEnding = FindLineEnding(block.OpenBraceToken.TrailingTrivia);
        if (lineEnding is not null)
        {
            return lineEnding.Value;
        }

        string text = block.SyntaxTree.GetText().ToString();
        return SyntaxFactory.EndOfLine(
            text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n");
    }

    private static SyntaxTrivia? FindLineEnding(SyntaxTriviaList leadingTrivia)
    {
        foreach (var trivia in leadingTrivia)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return trivia;
            }
        }

        return null;
    }
}

