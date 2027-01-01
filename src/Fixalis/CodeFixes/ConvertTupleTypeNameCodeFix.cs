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
/// Rewrites a <c>ValueTuple&lt;...&gt;</c> or <c>Tuple&lt;...&gt;</c> type name
/// into tuple syntax, and extracts the shape into a named record through the
/// same code path <see cref="ExtractTupleTypeCodeFix"/> uses. The <c>Tuple</c>
/// action changes a reference type into a value tuple and is therefore labelled
/// semantic safety unproven.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ConvertTupleTypeNameCodeFix))]
public sealed class ConvertTupleTypeNameCodeFix
    : CodeFixProvider
{
    public const string ValueTupleTitle = "Use tuple syntax";
    public const string TupleTitle = "Use value tuple syntax (semantic safety unproven)";
    public const string ValueTupleEquivalenceKey = "ValueTupleSyntax";
    public const string TupleEquivalenceKey = "TupleSyntax";
    public const string ExtractionTitle = TupleTypeExtraction.Title;
    public const string ExtractionEquivalenceKey = TupleTypeExtraction.EquivalenceKey;

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0022"];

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

        foreach (var diagnostic in context.Diagnostics)
        {
            var genericName = root.FindNode(diagnostic.Location.SourceSpan)
                .FirstAncestorOrSelf<GenericNameSyntax>();

            if (genericName is null)
            {
                continue;
            }

            string typeName = genericName.Identifier.ValueText;
            if (typeName is not ("ValueTuple" or "Tuple"))
            {
                continue;
            }

            await RegisterExtractionAsync(
                context,
                semanticModel,
                genericName,
                diagnostic);

            if (!TryBuildTupleType(genericName, out var tupleType))
            {
                continue;
            }

            bool isValueTuple = typeName == "ValueTuple";
            var replacementNode = GetReplacementNode(genericName);

            context.RegisterCodeFix(
                CodeAction.Create(
                    isValueTuple ? ValueTupleTitle : TupleTitle,
                    cancellationToken => ReplaceAsync(
                        context.Document,
                        replacementNode,
                        tupleType,
                        cancellationToken),
                    isValueTuple ? ValueTupleEquivalenceKey : TupleEquivalenceKey),
                diagnostic);
        }
    }

    /// <summary>
    /// Offers the type extraction #29 asks for. The whole rewrite, including the
    /// deepest-common-namespace placement, is the shared
    /// <see cref="TupleTypeExtraction"/> path.
    /// </summary>
    private static async Task RegisterExtractionAsync(
        CodeFixContext context,
        SemanticModel? semanticModel,
        GenericNameSyntax genericName,
        Diagnostic diagnostic)
    {
        if (semanticModel is null
            || semanticModel.GetSymbolInfo(genericName, context.CancellationToken).Symbol
                is not INamedTypeSymbol tupleSymbol)
        {
            return;
        }

        var apply = await TupleTypeExtraction.TryCreateApplyActionAsync(
            context.Document,
            tupleSymbol,
            reportedTypeNode: null,
            TupleTypeExtraction.GetHintName(genericName),
            context.CancellationToken);

        if (apply is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                ExtractionTitle,
                _ => apply(),
                ExtractionEquivalenceKey),
            diagnostic);
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        SyntaxNode node,
        TupleTypeSyntax tupleType,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var replacement = tupleType.WithTriviaFrom(node);
        var newRoot = root.ReplaceNode(node, replacement);
        return document.WithSyntaxRoot(newRoot);
    }

    private static SyntaxNode GetReplacementNode(GenericNameSyntax genericName)
    {
        SyntaxNode node = genericName;

        while (node.Parent is QualifiedNameSyntax qualified
            && qualified.Right == node)
        {
            node = qualified;
        }

        return node;
    }

    private static bool TryBuildTupleType(
        GenericNameSyntax genericName,
        out TupleTypeSyntax tupleType)
    {
        tupleType = null!;

        var elements = new List<TypeSyntax>();
        TryCollectElements(genericName, elements);

        if (elements.Count < 2)
        {
            return false;
        }

        var tupleElements = elements
            .Select(static type => SyntaxFactory.TupleElement(type.WithoutTrivia()))
            .ToArray();

        var separators = Enumerable.Range(1, tupleElements.Length - 1)
            .Select(static _ => SyntaxFactory.Token(SyntaxKind.CommaToken)
                .WithTrailingTrivia(SyntaxFactory.Space))
            .ToArray();

        tupleType = SyntaxFactory.TupleType(
            SyntaxFactory.SeparatedList(tupleElements, separators));
        return true;
    }

    private static void TryCollectElements(
        GenericNameSyntax genericName,
        List<TypeSyntax> elements)
    {
        bool isValueTuple = genericName.Identifier.ValueText == "ValueTuple";
        var arguments = genericName.TypeArgumentList.Arguments;

        for (int i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];

            // ValueTuple's eighth argument is the Rest marker. Flatten a
            // nested ValueTuple so the tuple syntax has the real arity.
            if (isValueTuple
                && i == 7
                && argument is GenericNameSyntax
                {
                    Identifier.ValueText: "ValueTuple",
                } rest)
            {
                TryCollectElements(rest, elements);
                continue;
            }

            if (argument is GenericNameSyntax
                {
                    Identifier.ValueText: "ValueTuple",
                } nested
                && TryBuildTupleType(nested, out var nestedTuple))
            {
                elements.Add(nestedTuple);
                continue;
            }

            elements.Add(argument);
        }
    }
}

