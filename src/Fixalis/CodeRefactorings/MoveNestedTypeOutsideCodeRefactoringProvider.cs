// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Text;
using System.Text;

namespace Fixalis.CodeRefactorings;

/// <summary>
/// Offers to move a nested type out of its containing type, one level up or all
/// the way to the namespace. The accessibility becomes the most restricted the
/// new scope allows, and the qualified references in the same document lose
/// their prefix.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(MoveNestedTypeOutsideCodeRefactoringProvider))]
public sealed class MoveNestedTypeOutsideCodeRefactoringProvider
    : CodeRefactoringProvider
{
    public const string Title = "Move the nested type outside";
    public const string OneLevelUpTitle = "Move the type one level up";
    public const string NamespaceTitle = "Move the type to the namespace";
    public const string OneLevelUpEquivalenceKey = "MoveNestedTypeOutside.OneLevelUp";
    public const string NamespaceEquivalenceKey = "MoveNestedTypeOutside.Namespace";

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

        var type = root.FindToken(context.Span.Start)
            .Parent?
            .FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (type?.Parent is not TypeDeclarationSyntax containingType)
        {
            return;
        }

        if (semanticModel.GetDeclaredSymbol(type, context.CancellationToken)
            is not INamedTypeSymbol typeSymbol)
        {
            return;
        }

        // A definition another document names cannot move on its own.
        var references = await SymbolFinder.FindReferencesAsync(
            typeSymbol,
            context.Document.Project.Solution,
            context.CancellationToken);
        if (references.Any(reference => reference.Locations.Any(
            location => location.Document.Id != context.Document.Id)))
        {
            return;
        }

        SourceText text = await context.Document.GetTextAsync(context.CancellationToken);

        SyntaxNode oneLevelUpTarget = containingType.Parent!;
        SyntaxNode namespaceTarget = GetNamespaceTarget(containingType);

        if (oneLevelUpTarget == namespaceTarget)
        {
            // A single level of nesting already targets the namespace, so the
            // one useful action is the namespace move.
            Register(namespaceTarget, NamespaceTitle, NamespaceEquivalenceKey);
        }
        else
        {
            Register(oneLevelUpTarget, OneLevelUpTitle, OneLevelUpEquivalenceKey);
            Register(namespaceTarget, NamespaceTitle, NamespaceEquivalenceKey);
        }

        return;

        void Register(SyntaxNode target, string title, string equivalenceKey)
        {
            var changes = TryPlan(
                root,
                type,
                target,
                text,
                semanticModel,
                context.CancellationToken);
            if (changes is null)
            {
                return;
            }

            context.RegisterRefactoring(
                CodeAction.Create(
                    title,
                    cancellationToken => ApplyAsync(context.Document, changes, cancellationToken),
                    equivalenceKey));
        }
    }

    private static SyntaxNode GetNamespaceTarget(SyntaxNode containingType)
    {
        SyntaxNode current = containingType;
        while (current.Parent is TypeDeclarationSyntax)
        {
            current = current.Parent;
        }

        return current.Parent!;
    }

    private static IReadOnlyList<TextChange>? TryPlan(
        SyntaxNode root,
        TypeDeclarationSyntax type,
        SyntaxNode target,
        SourceText text,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        string? typeIndentation = DeclarationMoveHelpers.LeadingWhitespace(text, type);
        if (typeIndentation is null)
        {
            return null;
        }

        string? targetIndentation = GetTargetIndentation(text, target);
        if (targetIndentation is null)
        {
            return null;
        }

        string newLine = DeclarationMoveHelpers.NewLine(text);
        string declaration = BuildDeclaration(type, targetIndentation, typeIndentation, newLine);

        // The target always holds at least the type that contains the moved one,
        // so the declaration is inserted after its last member and the original
        // is removed.
        int insertionPosition = GetInsertionPosition(target);
        var changes = new List<TextChange>
        {
            new(
                new TextSpan(insertionPosition, 0),
                newLine + newLine + targetIndentation + declaration),
            new(
                TextSpan.FromBounds(
                    type.FullSpan.Start,
                    DeclarationMoveHelpers.SkipTrailingBlankLine(text, type.FullSpan.End)),
                string.Empty),
        };

        foreach (var qualified in FindQualifiedReferences(root, type, semanticModel, cancellationToken))
        {
            changes.Add(new TextChange(qualified.Span, type.Identifier.ValueText));
        }

        changes.Sort(static (left, right) => left.Span.Start.CompareTo(right.Span.Start));

        for (int index = 1; index < changes.Count; index++)
        {
            if (changes[index].Span.Start < changes[index - 1].Span.End)
            {
                return null;
            }
        }

        return changes;
    }

    private static string BuildDeclaration(
        TypeDeclarationSyntax type,
        string targetIndentation,
        string typeIndentation,
        string newLine)
    {
        var builder = new StringBuilder(type.ToString());

        var accessibilityModifiers = type.Modifiers
            .Where(static modifier => modifier.Kind() is
                SyntaxKind.PrivateKeyword
                or SyntaxKind.ProtectedKeyword
                or SyntaxKind.InternalKeyword
                or SyntaxKind.PublicKeyword)
            .ToList();

        if (accessibilityModifiers.Count is 0)
        {
            int keywordOffset = type.Keyword.SpanStart - type.SpanStart;
            builder.Insert(keywordOffset, "internal ");
        }
        else
        {
            // private, protected and private-protected cannot leave the type, so
            // the widest the new scope allows is internal. public and internal
            // already work at the namespace level.
            bool needsInternal = accessibilityModifiers.Any(static modifier =>
                modifier.IsKind(SyntaxKind.PrivateKeyword)
                || modifier.IsKind(SyntaxKind.ProtectedKeyword));

            if (needsInternal)
            {
                int start = accessibilityModifiers[0].SpanStart - type.SpanStart;
                int end = accessibilityModifiers[accessibilityModifiers.Count - 1].Span.End
                    - type.SpanStart;
                builder.Remove(start, end - start);
                builder.Insert(start, "internal");
            }
        }

        return DeclarationMoveHelpers.Reindent(
            builder.ToString(),
            typeIndentation,
            targetIndentation,
            newLine);
    }

    private static string? GetTargetIndentation(SourceText text, SyntaxNode target)
    {
        if (target is TypeDeclarationSyntax or BaseNamespaceDeclarationSyntax)
        {
            var members = GetMembers(target);
            if (members.Count > 0)
            {
                return DeclarationMoveHelpers.LeadingWhitespace(text, members[0]);
            }
        }

        return string.Empty;
    }

    private static int GetInsertionPosition(SyntaxNode target)
    {
        var members = GetMembers(target);
        return members[members.Count - 1].Span.End;
    }

    private static SyntaxList<MemberDeclarationSyntax> GetMembers(SyntaxNode target)
    {
        return target switch
        {
            TypeDeclarationSyntax type => type.Members,
            BaseNamespaceDeclarationSyntax ns => ns.Members,
            CompilationUnitSyntax unit => unit.Members,
            _ => default,
        };
    }

    private static IEnumerable<SyntaxNode> FindQualifiedReferences(
        SyntaxNode root,
        TypeDeclarationSyntax type,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        string name = type.Identifier.ValueText;

        if (semanticModel.GetDeclaredSymbol(type, cancellationToken) is not { } typeSymbol)
        {
            yield break;
        }

        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case QualifiedNameSyntax qualified
                    when qualified.Right.Identifier.ValueText == name
                    && semanticModel.GetSymbolInfo(qualified.Right, cancellationToken).Symbol
                        is { } qualifiedSymbol
                    && SymbolEqualityComparer.Default.Equals(qualifiedSymbol, typeSymbol):
                    // The outermost qualifier carries the full path, so replacing
                    // it drops every prefix at once.
                    yield return qualified.Parent is QualifiedNameSyntax
                        ? qualified.Parent
                        : qualified;
                    break;

                case MemberAccessExpressionSyntax access
                    when access.Name.Identifier.ValueText == name
                    && semanticModel.GetSymbolInfo(access, cancellationToken).Symbol
                        is { } accessSymbol
                    && SymbolEqualityComparer.Default.Equals(accessSymbol, typeSymbol):
                    yield return access;
                    break;
            }
        }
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

