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
/// Removes a redundant using alias, but only when the unaliased spelling binds to
/// the same symbol everywhere in the document.
/// </summary>
/// <remarks>
/// <para>
/// The diagnostic only proves that the alias name equals the last segment of the
/// aliased name. Whether the alias can be dropped is a binding question, so the
/// fix answers it by removing the directive in a detached syntax tree, rebuilding
/// the compilation, and comparing two things against the original:
/// </para>
/// <list type="bullet">
/// <item>every identifier that survives the removal resolves to the same symbol;</item>
/// <item>the file gains no new compiler error.</item>
/// </list>
/// <para>
/// A genuinely disambiguating alias therefore stays untouched: either the
/// unaliased spelling resolves to a different symbol, or it becomes ambiguous or
/// unresolvable. Because the alias name equals the last segment of the target,
/// removing the directive never rewrites the identifier text.
/// </para>
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RedundantNamespaceAliasCodeFix))]
public sealed class RedundantNamespaceAliasCodeFix
    : CodeFixProvider
{
    public const string Title = "Remove the redundant alias";
    public const string EquivalenceKey = nameof(RedundantNamespaceAliasCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0027"];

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
            var usingDirective = root.FindNode(diagnostic.Location.SourceSpan)
                .FirstAncestorOrSelf<UsingDirectiveSyntax>();

            if (usingDirective?.Alias is null)
            {
                continue;
            }

            if (!await PreservesAllBindingsAsync(
                    context.Document,
                    root,
                    usingDirective,
                    semanticModel,
                    context.CancellationToken))
            {
                continue;
            }

            var location = diagnostic.Location;
            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => RemoveAliasAsync(
                        context.Document,
                        location,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Document> RemoveAliasAsync(
        Document document,
        Location location,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var usingDirective = root.FindNode(location.SourceSpan)
            .FirstAncestorOrSelf<UsingDirectiveSyntax>();

        if (usingDirective?.Alias is null)
        {
            return document;
        }

        var newRoot = root.RemoveNode(usingDirective, SyntaxRemoveOptions.KeepNoTrivia);
        return newRoot is null
            ? document
            : document.WithSyntaxRoot(newRoot);
    }

    private static async Task<bool> PreservesAllBindingsAsync(
        Document document,
        SyntaxNode root,
        UsingDirectiveSyntax removedDirective,
        SemanticModel originalModel,
        CancellationToken cancellationToken)
    {
        var compilation = await document.Project.GetCompilationAsync(cancellationToken);
        if (compilation is null)
        {
            return false;
        }

        var newRoot = root.RemoveNode(removedDirective, SyntaxRemoveOptions.KeepNoTrivia);
        if (newRoot is null)
        {
            return false;
        }

        var newCompilation = compilation.ReplaceSyntaxTree(root.SyntaxTree, newRoot.SyntaxTree);
        var newModel = newCompilation.GetSemanticModel(newRoot.SyntaxTree);

        if (!ResolvesEveryIdentifierToTheSameSymbol(
                root,
                newRoot,
                removedDirective,
                originalModel,
                newModel,
                cancellationToken))
        {
            return false;
        }

        return !AddsCompilerError(originalModel, newModel, cancellationToken);
    }

    private static bool ResolvesEveryIdentifierToTheSameSymbol(
        SyntaxNode root,
        SyntaxNode newRoot,
        UsingDirectiveSyntax removedDirective,
        SemanticModel originalModel,
        SemanticModel newModel,
        CancellationToken cancellationToken)
    {
        var originalIdentifiers = CollectIdentifiers(root, removedDirective);
        var newIdentifiers = CollectIdentifiers(newRoot, excludedDirective: null);

        if (originalIdentifiers.Count != newIdentifiers.Count)
        {
            return false;
        }

        for (int i = 0; i < originalIdentifiers.Count; i++)
        {
            var originalNode = originalIdentifiers[i].Parent;
            var newNode = newIdentifiers[i].Parent;

            bool originalIsBindable = originalNode is ExpressionSyntax or CrefSyntax;
            bool newIsBindable = newNode is ExpressionSyntax or CrefSyntax;

            if (!originalIsBindable || !newIsBindable)
            {
                continue;
            }

            var originalSymbol = ResolveSymbol(originalModel, originalNode!, cancellationToken);
            var newSymbol = ResolveSymbol(newModel, newNode!, cancellationToken);

            if (!SameSymbol(originalSymbol, newSymbol))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Every identifier token, in order, minus the directive that is being
    /// removed. Removing a node never reorders the remaining tokens, so the index
    /// pairs the same identifier in the original and in the modified tree.
    /// </summary>
    private static List<SyntaxToken> CollectIdentifiers(
        SyntaxNode root,
        UsingDirectiveSyntax? excludedDirective)
    {
        var identifiers = new List<SyntaxToken>();

        foreach (var token in root.DescendantTokens())
        {
            if (!token.IsKind(SyntaxKind.IdentifierToken))
            {
                continue;
            }

            if (excludedDirective is not null
                && excludedDirective.Span.Contains(token.Span))
            {
                continue;
            }

            identifiers.Add(token);
        }

        return identifiers;
    }

    private static ISymbol? ResolveSymbol(
        SemanticModel model,
        SyntaxNode node,
        CancellationToken cancellationToken)
    {
        var symbolInfo = model.GetSymbolInfo(node, cancellationToken);

        if (symbolInfo.Symbol is not null)
        {
            return symbolInfo.Symbol;
        }

        // An ambiguous reference has no symbol. A single candidate keeps the
        // comparison meaningful; two or more are treated as unresolved, which is
        // what makes the fix refuse to register.
        return symbolInfo.CandidateSymbols.Length == 1
            ? symbolInfo.CandidateSymbols[0]
            : null;
    }

    /// <summary>
    /// Two compilations describe the same declaration with different symbol
    /// instances, so the comparer only settles metadata symbols. A symbol that
    /// survives the removal keeps its kind, its fully qualified definition name
    /// and its containing assembly, so that triple is the identity used for
    /// source symbols.
    /// </summary>
    private static bool SameSymbol(ISymbol? left, ISymbol? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        if (SymbolEqualityComparer.Default.Equals(left, right))
        {
            return true;
        }

        if (left.Kind != right.Kind)
        {
            return false;
        }

        return string.Equals(
                   left.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                   right.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                   StringComparison.Ordinal)
            && string.Equals(
                   left.ContainingAssembly?.Identity.GetDisplayName(),
                   right.ContainingAssembly?.Identity.GetDisplayName(),
                   StringComparison.Ordinal);
    }

    /// <summary>
    /// Only the tree that loses the directive can gain an error, so the
    /// diagnostics of that tree are compared before and after the removal.
    /// </summary>
    private static bool AddsCompilerError(
        SemanticModel originalModel,
        SemanticModel newModel,
        CancellationToken cancellationToken)
    {
        var originalErrors = CountErrors(originalModel, cancellationToken);
        var newErrors = CountErrors(newModel, cancellationToken);

        return newErrors.Any(entry =>
            !originalErrors.TryGetValue(entry.Key, out int originalCount)
            || originalCount < entry.Value);
    }

    private static Dictionary<string, int> CountErrors(
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        return model
            .GetDiagnostics(cancellationToken: cancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .GroupBy(static diagnostic => diagnostic.Id, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);
    }
}

