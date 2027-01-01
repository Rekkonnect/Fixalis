// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

// FXL0108 says a required member must be supplied by the consumer, so the
// initializer is redundant: the required assignment replaces it. Removing it
// keeps the member required and drops the redundant work per construction.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RemoveRequiredMemberInitializerCodeFix))]
public sealed class RemoveRequiredMemberInitializerCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(RemoveRequiredMemberInitializerCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0108"];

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
            var value = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
                .FirstAncestorOrSelf<ExpressionSyntax>();

            if (value?.FirstAncestorOrSelf<EqualsValueClauseSyntax>() is not { } initializer)
            {
                continue;
            }

            var removalSpan = FindRemovalSpan(initializer);
            if (removalSpan is null)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Remove the redundant initializer",
                    cancellationToken => RemoveAsync(
                        context.Document,
                        removalSpan.Value,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static TextSpan? FindRemovalSpan(EqualsValueClauseSyntax initializer)
    {
        switch (initializer.Parent)
        {
            case PropertyDeclarationSyntax property:
                return TextSpan.FromBounds(
                    property.AccessorList?.Span.End ?? property.Identifier.Span.End,
                    property.Span.End);

            case VariableDeclaratorSyntax declarator:
                return TextSpan.FromBounds(
                    declarator.Identifier.Span.End,
                    initializer.Span.End);

            default:
                return null;
        }
    }

    private static async Task<Document> RemoveAsync(
        Document document,
        TextSpan removalSpan,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken);
        return document.WithText(
            text.WithChanges(new TextChange(removalSpan, string.Empty)));
    }
}

