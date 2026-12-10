// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities.General;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public static class SyntaxNodeExtensions
{
    public static IEnumerable<SyntaxNode> AnnotatedDescendantNodesAndSelf(
        this SyntaxNode root, bool descendIntoTrivia = true)
    {
        return root.DescendantNodesAndSelf(n => n.ContainsAnnotations, descendIntoTrivia);
    }

    public static IEnumerable<SyntaxNode> NodesWithAnnotationKind(
        this SyntaxNode root, string kind)
    {
        return root.GetAnnotatedNodes(kind);
    }

    public static IEnumerable<SyntaxNode> NodesWithAnnotation(
        this SyntaxNode root, string kind, string data)
    {
        return root.GetAnnotatedNodes(kind)
            .Where(node => node
                .GetAnnotations(kind)
                .Any(s => s.Data == data)
                )
            ;
    }

    public static IEnumerable<SyntaxNode> NodesWithAnnotation(
        this SyntaxNode root, SyntaxAnnotationIdentifier annotation)
    {
        return root.NodesWithAnnotation(annotation.Kind, annotation.Data);
    }

    public static SyntaxNode? FirstNodeWithAnnotationExcept(
        this SyntaxNode root,
        SyntaxAnnotationIdentifier annotation,
        SyntaxAnnotationIdentifier excludingAnnotation)
    {
        return root
            .NodesWithAnnotationExcept(
                annotation,
                excludingAnnotation)
            .FirstOrDefault()
            ;
    }

    public static IEnumerable<SyntaxNode> NodesWithAnnotationExcept(
        this SyntaxNode root,
        SyntaxAnnotationIdentifier annotation,
        SyntaxAnnotationIdentifier excludingAnnotation)
    {
        return root.GetAnnotatedNodes(annotation.Kind)
            .Where(node => node
                .GetAnnotations(annotation.Kind)
                .Any(s => s.Data == annotation.Data)
                )
            .Where(node => node
                .GetAnnotations(excludingAnnotation.Kind)
                .All(s => s.Data != excludingAnnotation.Data)
                )
            ;
    }

    public static TNode WithDummyAnnotation<TNode>(
        this TNode node)
        where TNode : SyntaxNode
    {
        return node.WithAdditionalAnnotations(
            CommonSyntaxAnnotations.CreateDummyAnnotation());
    }

    public static SyntaxNode? GetContainingDeclaration(this SyntaxNode node)
    {
        return node.FirstAncestorOrSelf<SyntaxNode>(ContainerDeclarationDeterminer);

        static bool ContainerDeclarationDeterminer(SyntaxNode node)
        {
            return node
                is BaseMethodDeclarationSyntax
                or AnonymousFunctionExpressionSyntax
                or LocalFunctionStatementSyntax
                or AccessorDeclarationSyntax
                or BasePropertyDeclarationSyntax
                ;
        }
    }

    public static bool HasYieldStatements(this SyntaxNode source)
    {
        return source
            .DescendantNodesAndSelf(
                node => node == source
                    || (node is not LocalFunctionStatementSyntax
                        and not AnonymousFunctionExpressionSyntax))
            .OfType<YieldStatementSyntax>()
            .Any();
    }

    public static bool HasAsyncModifier(this SyntaxTokenList modifiers)
    {
        return modifiers.Any(s => s.IsKind(SyntaxKind.AsyncKeyword));
    }

    public static bool IsAsync<TNode>(this TNode node)
        where TNode : SyntaxNode
    {
        return node switch
        {
            MethodDeclarationSyntax method
                => method.Modifiers.HasAsyncModifier(),
            LocalFunctionStatementSyntax localFunction
                => localFunction.Modifiers.HasAsyncModifier(),
            LambdaExpressionSyntax lambda
                => lambda.Modifiers.HasAsyncModifier(),
            AnonymousMethodExpressionSyntax method
                => method.Modifiers.HasAsyncModifier(),
            _ => false,
        };
    }

    public static bool HasStaticModifier(this SyntaxTokenList modifiers)
    {
        return modifiers.Any(s => s.IsKind(SyntaxKind.StaticKeyword));
    }

    public static bool IsStatic<TNode>(this TNode node)
        where TNode : SyntaxNode
    {
        return node switch
        {
            MethodDeclarationSyntax method
                => method.Modifiers.HasStaticModifier(),
            LocalFunctionStatementSyntax localFunction
                => localFunction.Modifiers.HasStaticModifier(),
            LambdaExpressionSyntax lambda
                => lambda.Modifiers.HasStaticModifier(),
            AnonymousMethodExpressionSyntax method
                => method.Modifiers.HasStaticModifier(),
            BasePropertyDeclarationSyntax property
                => property.Modifiers.HasStaticModifier(),
            _ => false,
        };
    }

    public static IEnumerable<SyntaxNode> DiscoverNodesWithAnnotation(
        this IEnumerable<SyntaxNode?> roots,
        string kind,
        string data)
    {
        return roots
            .SelectMany(root => root?.NodesWithAnnotation(kind, data));
    }

    public static SyntaxNode DeepestWithSameSpan(this SyntaxNode node)
    {
        var targetSpan = node.Span;
        var current = node;
        {
        start:
            foreach (var child in current.ChildNodes())
            {
                var childSpan = child.Span;
                if (childSpan.Length < targetSpan.Length)
                    return current;

                if (childSpan == targetSpan)
                {
                    current = child;
                    goto start;
                }
            }
        }

        return current;
    }

    public static int IndexInParent(this SyntaxNode node)
    {
        var parent = node.Parent;
        if (parent is null)
        {
            return -1;
        }

        // Kinda expensive, but should only be used in tests
        return parent.ChildNodes().ToList().IndexOf(node);
    }

    public static BlockSyntax BlockOrSelf(this StatementSyntax node)
    {
        if (node is BlockSyntax block)
        {
            return block;
        }
        return SyntaxFactory.Block(node);
    }

    public static TypeDeclarationSyntax? ContainingNonExtensionType(this SyntaxNode node)
    {
        return node.FirstAncestorOrSelf<TypeDeclarationSyntax>(
            s => s is not ExtensionDeclarationSyntax);
    }

    public static Dictionary<SyntaxNode, List<TNode>> GroupByContainingTypeDeclarations<TNode>(
        this IEnumerable<TNode> nodes)
        where TNode : SyntaxNode
    {
        return nodes
            .GroupBy(s => s.ContainingNonExtensionType() as SyntaxNode)
            .Where(s => s.Key is not null)
            .ToDictionary()!;
    }

    /// <summary>
    /// Determines whether the expression must be wrapped in parentheses to preserve accessing order.
    /// Handles cases like 'a' in 'a.b' with the intent to transform 'a' into an expression involving
    /// an operator, for instance 'a + x', resulting in '(a + x).b' to preserve the order of operators
    /// </summary>
    public static bool NeedsParenthesesForNonAccessOperatorInjection(this ExpressionSyntax expression)
    {
        var parent = expression.Parent;

        if (parent
            is InvocationExpressionSyntax
            or PrefixUnaryExpressionSyntax
            or PostfixUnaryExpressionSyntax)
        {
            return true;
        }

        return expression.SpansInLeftSideOfParent();
    }

    public static SyntaxNode AppendLeadingTrivia(
        this SyntaxNode node,
        SyntaxTriviaList append)
    {
        return node.WithLeadingTrivia(
            node.GetLeadingTrivia().AddRange(append));
    }

    public static SyntaxNode PrependTrailingTrivia(
        this SyntaxNode node,
        SyntaxTriviaList prepend)
    {
        return node.WithTrailingTrivia(
            node.GetTrailingTrivia().Prepend(prepend));
    }

    public static TNode WithElasticLeadingTrivia<TNode>(this TNode node)
        where TNode : SyntaxNode
    {
        return node.WithLeadingTrivia(SyntaxFactory.ElasticSpace);
    }

    public static TNode WithElasticTrailingTrivia<TNode>(this TNode node)
        where TNode : SyntaxNode
    {
        return node.WithTrailingTrivia(SyntaxFactory.ElasticSpace);
    }

    public static bool HasAncestorStructure<TParent1, TParent2>(
        this SyntaxNode node,
        out TParent1? parent1,
        out TParent2? parent2)
        where TParent1 : SyntaxNode
        where TParent2 : SyntaxNode
    {
        parent1 = node.Parent as TParent1;
        parent2 = parent1?.Parent as TParent2;
        return parent2 is not null;
    }

    public static bool HasAncestorStructure<TParent1, TParent2>(
        this SyntaxNode node)
        where TParent1 : SyntaxNode
        where TParent2 : SyntaxNode
    {
        return node.HasAncestorStructure<TParent1, TParent2>(out _, out _);
    }

    public static bool HasAncestorStructure<TParent1, TParent2, TParent3>(
        this SyntaxNode node,
        out TParent1? parent1,
        out TParent2? parent2,
        out TParent3? parent3)
        where TParent1 : SyntaxNode
        where TParent2 : SyntaxNode
        where TParent3 : SyntaxNode
    {
        parent1 = node.Parent as TParent1;
        parent2 = parent1?.Parent as TParent2;
        parent3 = parent2?.Parent as TParent3;
        return parent3 is not null;
    }

    public static bool HasAncestorStructure<TParent1, TParent2, TParent3>(
        this SyntaxNode node)
        where TParent1 : SyntaxNode
        where TParent2 : SyntaxNode
        where TParent3 : SyntaxNode
    {
        return node.HasAncestorStructure<TParent1, TParent2, TParent3>(
            out _, out _, out _);
    }

    public static bool HasAncestorStructure<TParent1, TParent2, TParent3, TParent4>(
        this SyntaxNode node,
        out TParent1? parent1,
        out TParent2? parent2,
        out TParent3? parent3,
        out TParent4? parent4)
        where TParent1 : SyntaxNode
        where TParent2 : SyntaxNode
        where TParent3 : SyntaxNode
        where TParent4 : SyntaxNode
    {
        parent1 = node.Parent as TParent1;
        parent2 = parent1?.Parent as TParent2;
        parent3 = parent2?.Parent as TParent3;
        parent4 = parent3?.Parent as TParent4;
        return parent4 is not null;
    }

    public static bool HasAncestorStructure<TParent1, TParent2, TParent3, TParent4>(
        this SyntaxNode node)
        where TParent1 : SyntaxNode
        where TParent2 : SyntaxNode
        where TParent3 : SyntaxNode
        where TParent4 : SyntaxNode
    {
        return node.HasAncestorStructure<TParent1, TParent2, TParent3, TParent4>(
            out _, out _, out _, out _);
    }
}

