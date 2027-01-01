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
/// Gives the tuple fields their inferred names. The names come from the shared
/// <see cref="TupleFieldNameScorer"/>, so the vocabulary is
/// <c>Key</c>, <c>Number</c>, <c>Value</c>, <c>Text</c> and <c>Id</c>, a numeric
/// suffix appears only on a collision, and a name the declaration or the
/// initializer already hints is kept.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NameTupleFieldsCodeFix))]
public sealed class NameTupleFieldsCodeFix
    : CodeFixProvider
{
    public const string Title = "Name the tuple fields";
    public const string EquivalenceKey = "NameTupleFields";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0023"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken);
        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(
                diagnostic.Location.SourceSpan,
                getInnermostNodeForTie: true);

            if (GetDeclaredTypeSyntax(node) is not TupleTypeSyntax tupleTypeSyntax
                || semanticModel.GetTypeInfo(tupleTypeSyntax, context.CancellationToken).Type
                    is not INamedTypeSymbol { IsTupleType: true } tupleType)
            {
                continue;
            }

            string hintName = TupleTypeExtraction.GetHintName(node);
            var hintedNames = TupleTypeExtraction.CollectHintedNames(tupleType, node);
            var named = NameTupleType(
                tupleTypeSyntax,
                tupleType,
                hintedNames,
                hintName);

            if (named is null)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => ReplaceAsync(
                        context.Document,
                        tupleTypeSyntax,
                        named,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static TypeSyntax? GetDeclaredTypeSyntax(SyntaxNode node)
    {
        foreach (var ancestor in node.AncestorsAndSelf())
        {
            switch (ancestor)
            {
                case ParameterSyntax parameter:
                    return parameter.Type;

                case MethodDeclarationSyntax method:
                    return method.ReturnType;

                case LocalFunctionStatementSyntax localFunction:
                    return localFunction.ReturnType;

                case PropertyDeclarationSyntax property:
                    return property.Type;

                case IndexerDeclarationSyntax indexer:
                    return indexer.Type;

                case VariableDeclaratorSyntax declarator
                    when declarator.Parent is VariableDeclarationSyntax declaration:
                    return declaration.Type;

                case DelegateDeclarationSyntax delegateDeclaration:
                    return delegateDeclaration.ReturnType;
            }
        }

        return null;
    }

    private static TupleTypeSyntax? NameTupleType(
        TupleTypeSyntax syntax,
        INamedTypeSymbol tupleType,
        IReadOnlyList<string?> hintedNames,
        string hintName)
    {
        var elementTypes = tupleType.TupleElements
            .Select(static element => element.Type)
            .ToArray();

        if (elementTypes.Length != syntax.Elements.Count)
        {
            return null;
        }

        var names = TupleFieldNameScorer.Score(elementTypes, hintedNames, hintName);
        var elements = syntax.Elements;

        for (int i = 0; i < elements.Count; i++)
        {
            var element = elements[i];
            var elementTypeSyntax = element.Type;

            if (elementTypeSyntax is TupleTypeSyntax nestedSyntax
                && elementTypes[i] is INamedTypeSymbol { IsTupleType: true } nestedTuple
                && NameTupleType(
                    nestedSyntax,
                    nestedTuple,
                    TupleTypeExtraction.CollectHintedNames(nestedTuple, null),
                    hintName) is { } namedNested)
            {
                elementTypeSyntax = namedNested;
            }

            var identifier = element.Identifier.IsKind(SyntaxKind.None)
                ? SyntaxFactory.Identifier(
                    IdentifierLeadingTrivia(elementTypeSyntax),
                    names[i],
                    SyntaxFactory.TriviaList())
                : element.Identifier;

            elements = elements.Replace(
                element,
                element.WithType(elementTypeSyntax).WithIdentifier(identifier));
        }

        return syntax.WithElements(elements);
    }

    private static SyntaxTriviaList IdentifierLeadingTrivia(TypeSyntax typeSyntax)
    {
        return typeSyntax.GetTrailingTrivia().Any(static trivia => !trivia.IsKind(SyntaxKind.None))
            ? SyntaxFactory.TriviaList()
            : SyntaxFactory.TriviaList(SyntaxFactory.Space);
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        TupleTypeSyntax original,
        TupleTypeSyntax replacement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(root.ReplaceNode(original, replacement));
    }
}

