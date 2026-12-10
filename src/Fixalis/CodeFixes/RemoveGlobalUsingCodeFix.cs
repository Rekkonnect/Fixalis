// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

// Removing a global using can break code that relied on it, so the title says
// the semantic safety is unproven. Each invocation removes exactly one using;
// the classic batch fixer handles multiple diagnostics independently.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RemoveGlobalUsingCodeFix))]
public sealed class RemoveGlobalUsingCodeFix
    : CodeFixProvider
{
    public const string Title = "Remove this global using (semantic safety unproven)";
    public const string EquivalenceKey = nameof(RemoveGlobalUsingCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0025"];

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
            var usingDirective = root.FindToken(diagnostic.Location.SourceSpan.Start)
                .Parent?
                .FirstAncestorOrSelf<UsingDirectiveSyntax>();

            if (usingDirective is null)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => RemoveAsync(
                        context.Document,
                        usingDirective,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Solution> RemoveAsync(
        Document document,
        UsingDirectiveSyntax usingDirective,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document.Project.Solution;
        }

        var newRoot = root.RemoveNode(
            usingDirective,
            SyntaxRemoveOptions.KeepNoTrivia);

        return newRoot is null
            ? document.Project.Solution
            : document.WithSyntaxRoot(newRoot).Project.Solution;
    }
}

