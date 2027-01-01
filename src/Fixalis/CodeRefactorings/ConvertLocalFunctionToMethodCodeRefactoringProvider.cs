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
/// Moves a local function out to a private method on the containing type when it
/// has exactly one call in the document and reads nothing from the enclosing
/// method, so the move cannot turn a capture into a missing symbol.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(ConvertLocalFunctionToMethodCodeRefactoringProvider))]
public sealed class ConvertLocalFunctionToMethodCodeRefactoringProvider
    : CodeRefactoringProvider
{
    public const string Title = "Convert the local function to a private method";
    public const string EquivalenceKey = nameof(ConvertLocalFunctionToMethodCodeRefactoringProvider);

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

        var localFunction = root.FindToken(context.Span.Start)
            .Parent?
            .FirstAncestorOrSelf<LocalFunctionStatementSyntax>();
        var containingMethod = localFunction?.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (localFunction is null || containingMethod is null)
        {
            return;
        }

        var containingType = containingMethod.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (containingType is InterfaceDeclarationSyntax)
        {
            return;
        }

        if (semanticModel.GetDeclaredSymbol(localFunction, context.CancellationToken)
            is not IMethodSymbol localSymbol)
        {
            return;
        }

        SourceText text = await context.Document.GetTextAsync(context.CancellationToken);
        var changes = TryPlan(
            root,
            localFunction,
            localSymbol,
            containingMethod,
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

    private static IReadOnlyList<TextChange>? TryPlan(
        SyntaxNode root,
        LocalFunctionStatementSyntax localFunction,
        IMethodSymbol localSymbol,
        MethodDeclarationSyntax containingMethod,
        SourceText text,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (localFunction.AttributeLists.Count > 0)
        {
            return null;
        }

        string body = localFunction.Body?.ToString()
            ?? (localFunction.ExpressionBody is { } expressionBody ? expressionBody + ";" : string.Empty);
        if (body.Length is 0)
        {
            return null;
        }

        // Nothing from the enclosing method may be read: after the move those
        // symbols are out of scope, and the action would produce broken code.
        foreach (var identifier in localFunction.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            switch (semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol)
            {
                case IParameterSymbol parameter
                    when !SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, localSymbol):
                case ILocalSymbol local
                    when !SymbolEqualityComparer.Default.Equals(local.ContainingSymbol, localSymbol):
                    return null;
            }
        }

        var call = DeclarationMoveHelpers.FindSingleInvocation(
            root,
            localSymbol,
            semanticModel,
            cancellationToken);
        if (call is null)
        {
            return null;
        }

        string? memberIndentation = DeclarationMoveHelpers.LeadingWhitespace(text, containingMethod);
        string? localIndentation = DeclarationMoveHelpers.LeadingWhitespace(text, localFunction);
        if (memberIndentation is null || localIndentation is null)
        {
            return null;
        }

        string newLine = DeclarationMoveHelpers.NewLine(text);
        string modifiers = localFunction.Modifiers.Any(SyntaxKind.StaticKeyword)
            ? "private static "
            : "private ";
        if (localFunction.Modifiers.Any(SyntaxKind.AsyncKeyword))
        {
            modifiers += "async ";
        }

        string signature = modifiers
            + localFunction.ReturnType
            + " "
            + localFunction.Identifier.ValueText
            + localFunction.ParameterList;

        var declaration = new System.Text.StringBuilder();
        declaration
            .Append(memberIndentation)
            .Append(signature);

        if (localFunction.Body is null)
        {
            declaration
                .Append(' ')
                .Append(body);
        }
        else
        {
            declaration
                .Append(newLine)
                .Append(memberIndentation)
                .Append(DeclarationMoveHelpers.Reindent(
                    body,
                    localIndentation,
                    memberIndentation,
                    newLine));
        }

        bool useThis = !localFunction.Modifiers.Any(SyntaxKind.StaticKeyword)
            && call.FirstAncestorOrSelf<MethodDeclarationSyntax>() is { } callMethod
            && !callMethod.Modifiers.Any(SyntaxKind.StaticKeyword);

        var changes = new List<TextChange>
        {
            new(
                call.Expression.Span,
                useThis
                    ? "this." + localFunction.Identifier.ValueText
                    : localFunction.Identifier.ValueText),
            new(
                new TextSpan(containingMethod.Span.End, 0),
                newLine + newLine + declaration),
            new(
                TextSpan.FromBounds(
                    localFunction.FullSpan.Start,
                    DeclarationMoveHelpers.SkipTrailingBlankLine(text, localFunction.FullSpan.End)),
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

