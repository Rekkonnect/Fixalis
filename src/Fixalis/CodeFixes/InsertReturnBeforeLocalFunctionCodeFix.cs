// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;
using System.Composition;

namespace Fixalis.CodeFixes;

/// <summary>
/// Inserts the terminating <c>return;</c> before the local functions of a
/// method. It applies only when every statement after the first local function
/// is another local function, so the inserted return cannot skip live code, and
/// only when the method returns no value.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InsertReturnBeforeLocalFunctionCodeFix))]
public sealed class InsertReturnBeforeLocalFunctionCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(InsertReturnBeforeLocalFunctionCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0102"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var localFunction = root?
            .FindNode(context.Span)
            .FirstAncestorOrSelf<LocalFunctionStatementSyntax>();

        if (localFunction is null
            || localFunction.Parent is not BlockSyntax body
            || body.Parent is not MethodDeclarationSyntax method)
        {
            return;
        }

        if (!IsTail(body, localFunction))
        {
            return;
        }

        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        if (semanticModel?.GetDeclaredSymbol(method, context.CancellationToken)
            is not IMethodSymbol methodSymbol
            || !ReturnsNoValue(methodSymbol))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                "Add 'return' before the local functions",
                cancellationToken => InsertReturnAsync(
                    context.Document, body, localFunction, cancellationToken),
                EquivalenceKey),
            context.Diagnostics);
    }

    private static bool IsTail(BlockSyntax body, LocalFunctionStatementSyntax localFunction)
    {
        int index = body.Statements.IndexOf(localFunction);
        if (index < 0)
        {
            return false;
        }

        for (int next = index + 1; next < body.Statements.Count; next++)
        {
            if (body.Statements[next] is not LocalFunctionStatementSyntax)
            {
                return false;
            }
        }

        return true;
    }

    private static bool ReturnsNoValue(IMethodSymbol method)
    {
        if (method.ReturnsVoid)
        {
            return true;
        }

        if (method.ReturnType is not INamedTypeSymbol returnType
            || returnType.ContainingNamespace?.ToDisplayString() != "System.Threading.Tasks")
        {
            return false;
        }

        return method.IsAsync
            && returnType.Name is "Task" or "ValueTask"
            && returnType.Arity is 0;
    }

    private static async Task<Document> InsertReturnAsync(
        Document document,
        BlockSyntax body,
        LocalFunctionStatementSyntax localFunction,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        int index = body.Statements.IndexOf(localFunction);

        // The declaration keeps its own leading trivia, so only the indentation
        // moves to the new return; the document decides the line ending.
        SyntaxTrivia indentation = localFunction
            .GetLeadingTrivia()
            .LastOrDefault(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));

        var text = await document.GetTextAsync(cancellationToken);
        string newLine = text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";

        var returnStatement = SyntaxFactory.ReturnStatement()
            .WithLeadingTrivia(indentation)
            .WithTrailingTrivia(SyntaxFactory.ParseTrailingTrivia(newLine));

        var statements = body.Statements.Insert(index, returnStatement);

        return document.WithSyntaxRoot(
            root.ReplaceNode(body, body.WithStatements(statements)));
    }
}

