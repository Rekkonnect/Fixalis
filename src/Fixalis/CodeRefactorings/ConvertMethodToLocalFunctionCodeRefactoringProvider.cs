// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Fixalis.CodeRefactorings;

/// <summary>
/// Moves a private method into the method that holds its only call, as a local
/// function. The call becomes a plain name, so nothing else changes: the body
/// keeps its text and only its indentation moves.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(ConvertMethodToLocalFunctionCodeRefactoringProvider))]
public sealed class ConvertMethodToLocalFunctionCodeRefactoringProvider
    : CodeRefactoringProvider
{
    public const string Title = "Convert the method to a local function at its only call";
    public const string EquivalenceKey = nameof(ConvertMethodToLocalFunctionCodeRefactoringProvider);

    public string CodeRefactoringTitle => Title;

    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        if (root is null || semanticModel is null)
        {
            return;
        }

        var method = root.FindToken(context.Span.Start)
            .Parent?
            .FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method is null || !IsConvertible(method))
        {
            return;
        }

        var methodSymbol = semanticModel.GetDeclaredSymbol(method, context.CancellationToken);
        if (methodSymbol is null)
        {
            return;
        }

        SourceText text = await context.Document.GetTextAsync(context.CancellationToken);
        var changes = TryPlan(
            root,
            method,
            methodSymbol,
            text,
            semanticModel,
            context.CancellationToken);
        if (changes is null)
        {
            return;
        }

        context.RegisterRefactoring(
            CodeAction.Create(
                CodeRefactoringTitle,
                cancellationToken => ApplyAsync(context.Document, changes, cancellationToken),
                EquivalenceKey));
    }

    private static bool IsConvertible(MethodDeclarationSyntax method)
    {
        if (method.TypeParameterList is not null
            || method.AttributeLists.Count > 0
            || method.ExplicitInterfaceSpecifier is not null)
        {
            return false;
        }

        foreach (var modifier in method.Modifiers)
        {
            switch (modifier.Kind())
            {
                case SyntaxKind.PrivateKeyword:
                case SyntaxKind.StaticKeyword:
                case SyntaxKind.AsyncKeyword:
                    continue;
                case SyntaxKind.PublicKeyword:
                case SyntaxKind.InternalKeyword:
                case SyntaxKind.ProtectedKeyword:
                case SyntaxKind.VirtualKeyword:
                case SyntaxKind.OverrideKeyword:
                case SyntaxKind.AbstractKeyword:
                case SyntaxKind.PartialKeyword:
                case SyntaxKind.ExternKeyword:
                    return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<TextChange>? TryPlan(
        SyntaxNode root,
        MethodDeclarationSyntax method,
        IMethodSymbol methodSymbol,
        SourceText text,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var call = DeclarationMoveHelpers.FindSingleInvocation(
            root,
            methodSymbol,
            semanticModel,
            cancellationToken);
        if (call is null)
        {
            return null;
        }

        var statement = call.FirstAncestorOrSelf<StatementSyntax>();
        if (statement?.Parent is not BlockSyntax)
        {
            return null;
        }

        string? statementIndentation = DeclarationMoveHelpers.LeadingWhitespace(text, statement);
        string? methodIndentation = DeclarationMoveHelpers.LeadingWhitespace(text, method);
        if (statementIndentation is null || methodIndentation is null)
        {
            return null;
        }

        string newLine = DeclarationMoveHelpers.NewLine(text);
        string body = method.Body?.ToString()
            ?? (method.ExpressionBody is { } expressionBody ? expressionBody + ";" : string.Empty);
        if (body.Length is 0)
        {
            return null;
        }

        string asyncModifier = method.Modifiers.Any(SyntaxKind.AsyncKeyword)
            ? "async "
            : string.Empty;
        string signature = asyncModifier
            + method.ReturnType
            + " "
            + method.Identifier.ValueText
            + method.ParameterList;

        var declaration = new System.Text.StringBuilder();
        declaration
            .Append(statementIndentation)
            .Append(signature);

        if (method.Body is null)
        {
            // An expression body keeps its arrow on the signature line.
            declaration
                .Append(' ')
                .Append(body);
        }
        else
        {
            declaration
                .Append(newLine)
                .Append(statementIndentation)
                .Append(DeclarationMoveHelpers.Reindent(
                    body,
                    methodIndentation,
                    statementIndentation,
                    newLine));
        }

        declaration.Append(newLine);

        var changes = new List<TextChange>
        {
            new(call.Expression.Span, method.Identifier.ValueText),
            new(new TextSpan(statement.FullSpan.Start, 0), declaration.ToString()),
            new(
                TextSpan.FromBounds(
                    method.FullSpan.Start,
                    DeclarationMoveHelpers.SkipTrailingBlankLine(text, method.FullSpan.End)),
                string.Empty),
        };

        changes.Sort(static (left, right) => left.Span.Start.CompareTo(right.Span.Start));
        return changes;
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        IReadOnlyList<TextChange> changes,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken);
        return document.WithText(text.WithChanges(changes));
    }
}

