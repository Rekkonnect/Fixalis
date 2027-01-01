// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;
using Fixalis.Analyzers;

namespace Fixalis.CodeFixes;

/// <summary>
/// Moves a filter in front of the work it currently follows, which is the
/// canonical filter, then transform, then group, then output order. A filter
/// that runs first rejects the elements before the sequence is projected,
/// sorted or grouped.
/// <para>
/// The rewrite is offered only where it is mechanically safe:
/// </para>
/// <list type="bullet">
/// <item>
/// A sort does not change the element type, so the filter and its predicate are
/// moved in front of the whole sort chain untouched.
/// </item>
/// <item>
/// A projection changes the element type, so the predicate is rewritten in
/// terms of the source element by substituting the projection into it. That is
/// possible only when the predicate is a plain lambda that consumes the
/// projection and the projection is an identifier or a member access chain.
/// </item>
/// <item>
/// When the projection is directly consumed by <c>FirstOrDefault()</c> and the
/// projection is a single instance member, the filter is folded into the
/// producing call instead: <c>Where(...).Select(x =&gt; x.Member).FirstOrDefault()</c>
/// becomes <c>FirstOrDefault(predicate)?.Member</c>.
/// </item>
/// </list>
/// <para>
/// Everything else - a grouping, a distinct, a reverse, a trimming operator, an
/// index-based predicate, a method group predicate, a predicate that ignores the
/// projection, a computed projection - is reported without a fix.
/// </para>
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(LinqFilteringOrderCodeFix))]
public sealed class LinqFilteringOrderCodeFix
    : CodeFixProvider
{
    public const string FilterBeforeSortTitle = "Filter before the sort";
    public const string FilterBeforeProjectionTitle = "Filter before the projection";
    public const string FoldIntoFirstOrDefaultTitle = "Fold the filter into 'FirstOrDefault'";
    public const string EquivalenceKey = nameof(LinqFilteringOrderCodeFix);

    private const string EnumerableTypeName = "System.Linq.Enumerable";

    private static readonly HashSet<string> SortOperations = new()
    {
        "OrderBy", "OrderByDescending", "ThenBy", "ThenByDescending",
    };

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0048"];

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
        if (semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var invocation = root.FindNode(diagnostic.Location.SourceSpan)
                .FirstAncestorOrSelf<InvocationExpressionSyntax>();
            if (invocation is null)
            {
                continue;
            }

            if (!TryCreateReplacement(
                    invocation,
                    semanticModel,
                    out var target,
                    out var replacement,
                    out string? title))
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    cancellationToken => ReplaceAsync(
                        context.Document,
                        target,
                        replacement,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        ExpressionSyntax target,
        ExpressionSyntax replacement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(root.ReplaceNode(target, replacement));
    }

    /// <summary>
    /// Builds the rewrite for a reported filter. <paramref name="target"/> is the
    /// node to replace, which is the whole produced chain when the filter is
    /// folded into a terminal call.
    /// </summary>
    private static bool TryCreateReplacement(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        out ExpressionSyntax target,
        out ExpressionSyntax replacement,
        out string title)
    {
        target = invocation;
        replacement = invocation;
        title = string.Empty;

        if (semanticModel.GetOperation(invocation) is not IInvocationOperation whereOperation)
        {
            return false;
        }

        if (whereOperation.TargetMethod.Name is not "Where"
            || whereOperation.TargetMethod.ContainingType?.ToDisplayString() is not EnumerableTypeName)
        {
            return false;
        }

        if (HasIndexParameter(whereOperation.TargetMethod))
        {
            // The index of an element changes when the filter moves, so the
            // indexed predicate is reported without a fix.
            return false;
        }

        if (invocation.Expression is not MemberAccessExpressionSyntax whereAccess
            || whereAccess.Expression is not InvocationExpressionSyntax producer)
        {
            return false;
        }

        if (semanticModel.GetOperation(producer) is not IInvocationOperation producerOperation)
        {
            return false;
        }

        if (producerOperation.TargetMethod.ContainingType?.ToDisplayString() is not EnumerableTypeName)
        {
            return false;
        }

        if (SortOperations.Contains(producerOperation.TargetMethod.Name))
        {
            return TryMoveBeforeSort(
                invocation,
                whereAccess,
                producer,
                semanticModel,
                out target,
                out replacement,
                out title);
        }

        if (producerOperation.TargetMethod.Name is "Select")
        {
            return TryMoveBeforeProjection(
                invocation,
                whereAccess,
                producer,
                producerOperation,
                semanticModel,
                out target,
                out replacement,
                out title);
        }

        return false;
    }

    private static bool TryMoveBeforeSort(
        InvocationExpressionSyntax invocation,
        MemberAccessExpressionSyntax whereAccess,
        InvocationExpressionSyntax producer,
        SemanticModel semanticModel,
        out ExpressionSyntax target,
        out ExpressionSyntax replacement,
        out string title)
    {
        target = invocation;
        replacement = invocation;
        title = string.Empty;

        // A sort does not change the element type, so the predicate keeps its
        // meaning and is moved along with the filter. The whole sort chain is
        // moved, otherwise the filter would merely sit after another sort.
        var sortInvocations = new List<InvocationExpressionSyntax>();
        ExpressionSyntax baseExpression = producer;

        while (baseExpression is InvocationExpressionSyntax chainInvocation
            && chainInvocation.Expression is MemberAccessExpressionSyntax chainAccess
            && semanticModel.GetOperation(chainInvocation) is IInvocationOperation chainOperation
            && chainOperation.TargetMethod.ContainingType?.ToDisplayString() is EnumerableTypeName
            && SortOperations.Contains(chainOperation.TargetMethod.Name))
        {
            sortInvocations.Add(chainInvocation);
            baseExpression = chainAccess.Expression;
        }

        if (sortInvocations.Count == 0)
        {
            return false;
        }

        if (IsFilteredChain(baseExpression, semanticModel))
        {
            // Reordering would leave the filter after another transformation.
            return false;
        }

        ExpressionSyntax reordered = invocation.WithExpression(
            whereAccess.WithExpression(baseExpression));

        for (int index = sortInvocations.Count - 1; index >= 0; index--)
        {
            var sortInvocation = sortInvocations[index];
            reordered = sortInvocation.WithExpression(
                ((MemberAccessExpressionSyntax)sortInvocation.Expression).WithExpression(reordered));
        }

        replacement = reordered.WithTriviaFrom(invocation);
        title = FilterBeforeSortTitle;
        return true;
    }

    private static bool TryMoveBeforeProjection(
        InvocationExpressionSyntax invocation,
        MemberAccessExpressionSyntax whereAccess,
        InvocationExpressionSyntax producer,
        IInvocationOperation producerOperation,
        SemanticModel semanticModel,
        out ExpressionSyntax target,
        out ExpressionSyntax replacement,
        out string title)
    {
        target = invocation;
        replacement = invocation;
        title = string.Empty;

        if (HasIndexParameter(producerOperation.TargetMethod))
        {
            // The projection depends on the element position.
            return false;
        }

        if (producer.Expression is not MemberAccessExpressionSyntax producerAccess)
        {
            return false;
        }

        var sourceExpression = producerAccess.Expression;

        if (IsFilteredChain(sourceExpression, semanticModel))
        {
            return false;
        }

        if (producer.ArgumentList.Arguments.Count != 1
            || invocation.ArgumentList.Arguments.Count != 1)
        {
            return false;
        }

        if (producer.ArgumentList.Arguments[0].Expression is not { } selectorExpression)
        {
            return false;
        }

        if (invocation.ArgumentList.Arguments[0].Expression is not { } predicateExpression)
        {
            return false;
        }

        if (!TryGetLambda(selectorExpression, out var selector)
            || !TryGetLambda(predicateExpression, out var predicate))
        {
            return false;
        }

        var composedPredicate = TryComposePredicate(predicate, selector, semanticModel);
        if (composedPredicate is null)
        {
            return false;
        }

        if (TryFoldIntoFirstOrDefault(
            invocation,
            producerOperation,
            selector,
            sourceExpression,
            composedPredicate,
            semanticModel,
            out var foldedInvocation,
            out var folded))
        {
            target = foldedInvocation!;
            replacement = folded!.WithTriviaFrom(target);
            title = FoldIntoFirstOrDefaultTitle;
            return true;
        }

        var newWhereCall = invocation
            .WithExpression(whereAccess.WithExpression(sourceExpression.WithoutTrivia()))
            .WithArgumentList(
                invocation.ArgumentList.WithArguments(
                    SyntaxFactory.SingletonSeparatedList(
                        invocation.ArgumentList.Arguments[0].WithExpression(composedPredicate))));

        replacement = producer
            .WithExpression(
                ((MemberAccessExpressionSyntax)producer.Expression).WithExpression(newWhereCall))
            .WithTriviaFrom(invocation);

        title = FilterBeforeProjectionTitle;
        return true;
    }

    /// <summary>
    /// Folds <c>Where(predicate).Select(x =&gt; x.Member).FirstOrDefault()</c> into
    /// <c>FirstOrDefault(predicate)?.Member</c>, which filters without projecting
    /// the whole sequence first. The fold is refused when the null-propagated
    /// member would change the static type of the chain or when the chain keeps
    /// using the result.
    /// </summary>
    private static bool TryFoldIntoFirstOrDefault(
        InvocationExpressionSyntax invocation,
        IInvocationOperation producerOperation,
        LambdaExpressionSyntax selector,
        ExpressionSyntax sourceExpression,
        SimpleLambdaExpressionSyntax composedPredicate,
        SemanticModel semanticModel,
        out InvocationExpressionSyntax? foldedInvocation,
        out ExpressionSyntax? folded)
    {
        foldedInvocation = null;
        folded = null;

        if (invocation.Parent is not MemberAccessExpressionSyntax
            {
                Name.Identifier.Text: "FirstOrDefault",
            } terminalAccess)
        {
            return false;
        }

        if (terminalAccess.Expression.Span != invocation.Span)
        {
            return false;
        }

        if (terminalAccess.Parent is not InvocationExpressionSyntax terminalInvocation
            || terminalInvocation.Expression is not MemberAccessExpressionSyntax terminalMemberAccess
            || terminalMemberAccess.Span != terminalAccess.Span
            || terminalInvocation.ArgumentList.Arguments.Count != 0)
        {
            return false;
        }

        // The null-propagated member must end the chain; a further member access
        // or invocation would not survive the rewrite.
        if (IsConsumedFurther(terminalInvocation))
        {
            return false;
        }

        if (semanticModel.GetOperation(terminalInvocation) is not IInvocationOperation terminalOperation
            || terminalOperation.TargetMethod.Name is not "FirstOrDefault"
            || terminalOperation.TargetMethod.ContainingType?.ToDisplayString() is not EnumerableTypeName)
        {
            return false;
        }

        if (selector.Body is not MemberAccessExpressionSyntax memberAccess
            || memberAccess.Name is not IdentifierNameSyntax memberName)
        {
            return false;
        }

        var selectorParameter = GetSingleParameter(selector);
        if (selectorParameter is null
            || !SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(memberAccess.Expression).Symbol,
                semanticModel.GetDeclaredSymbol(selectorParameter)))
        {
            return false;
        }

        ITypeSymbol? memberType = semanticModel.GetSymbolInfo(memberAccess).Symbol switch
        {
            IPropertySymbol { IsStatic: false } property => property.Type,
            IFieldSymbol { IsStatic: false } field => field.Type,
            _ => null,
        };

        if (memberType is null)
        {
            return false;
        }

        // '?.Member' needs an element and a member that tolerate null without
        // changing the static type of the chain.
        if (!IsNullableCapable(producerOperation.TargetMethod.TypeArguments[0])
            || !IsNullableCapable(memberType))
        {
            return false;
        }

        var firstOrDefaultCall = SyntaxFactory.InvocationExpression(
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                sourceExpression.WithoutTrivia(),
                SyntaxFactory.IdentifierName("FirstOrDefault")),
            SyntaxFactory.ArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument(composedPredicate))));

        folded = SyntaxFactory.ConditionalAccessExpression(
            firstOrDefaultCall,
            SyntaxFactory.MemberBindingExpression(
                SyntaxFactory.Token(SyntaxKind.DotToken),
                memberName.WithoutTrivia()));
        foldedInvocation = terminalInvocation;

        return true;
    }

    private static bool IsConsumedFurther(InvocationExpressionSyntax invocation)
    {
        return invocation.Parent switch
        {
            MemberAccessExpressionSyntax access => access.Expression.Span == invocation.Span,
            ElementAccessExpressionSyntax elementAccess => elementAccess.Expression.Span == invocation.Span,
            ConditionalAccessExpressionSyntax conditional => conditional.Expression.Span == invocation.Span,
            InvocationExpressionSyntax outerInvocation => outerInvocation.Expression.Span == invocation.Span,
            _ => false,
        };
    }

    private static SimpleLambdaExpressionSyntax? TryComposePredicate(
        LambdaExpressionSyntax predicate,
        LambdaExpressionSyntax selector,
        SemanticModel semanticModel)
    {
        var predicateParameter = GetSingleParameter(predicate);
        var selectorParameter = GetSingleParameter(selector);
        if (predicateParameter is null || selectorParameter is null)
        {
            return null;
        }

        if (selector.Body is not ExpressionSyntax selectorExpression)
        {
            return null;
        }

        // Only an identifier or a member access chain of properties and fields
        // is substituted verbatim. Every other projection would need
        // parentheses or is not a value at all (a method group cannot form a
        // member access chain), and parentheses change the meaning of some of
        // the positions the predicate parameter can occupy.
        if (!IsSimpleProjection(selectorExpression, semanticModel))
        {
            return null;
        }

        if (semanticModel.GetDeclaredSymbol(predicateParameter) is not IParameterSymbol predicateSymbol)
        {
            return null;
        }

        var occurrences = predicate.Body.DescendantNodesAndSelf()
            .OfType<IdentifierNameSyntax>()
            .Where(node => SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(node).Symbol,
                predicateSymbol))
            .ToList();

        // A predicate that ignores the projection cannot be expressed in terms
        // of the source element, so the chain is reported without a fix.
        if (occurrences.Count == 0)
        {
            return null;
        }

        // The composed lambda reuses the selector's parameter name, which fails
        // when the predicate references something else by that name.
        bool hasConflictingReference = predicate.Body.DescendantNodesAndSelf()
            .OfType<IdentifierNameSyntax>()
            .Any(node => node.Identifier.Text == selectorParameter.Identifier.Text
                && !SymbolEqualityComparer.Default.Equals(
                    semanticModel.GetSymbolInfo(node).Symbol,
                    predicateSymbol));
        if (hasConflictingReference)
        {
            return null;
        }

        var replacement = selectorExpression.WithoutTrivia();

        var substitution = new ParameterSubstitutionRewriter(
            semanticModel,
            predicateSymbol,
            replacement);

        if (substitution.Visit(predicate.Body) is not ExpressionSyntax composedBody
            || substitution.Failed)
        {
            return null;
        }

        var composedLambda = SyntaxFactory.SimpleLambdaExpression(
            selectorParameter.WithoutTrivia(),
            composedBody.WithoutTrivia());

        return composedLambda.WithArrowToken(
            composedLambda.ArrowToken.WithTrailingTrivia(SyntaxFactory.Space));
    }

    private static bool TryGetLambda(
        ExpressionSyntax expression,
        out LambdaExpressionSyntax lambda)
    {
        switch (expression)
        {
            case SimpleLambdaExpressionSyntax simple:
                lambda = simple;
                return true;

            case ParenthesizedLambdaExpressionSyntax parenthesized:
                lambda = parenthesized;
                return true;

            default:
                lambda = null!;
                return false;
        }
    }

    private static ParameterSyntax? GetSingleParameter(LambdaExpressionSyntax lambda)
    {
        ParameterSyntax? parameter = lambda switch
        {
            SimpleLambdaExpressionSyntax simple => simple.Parameter,
            ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenthesized
                => parenthesized.ParameterList.Parameters[0],
            _ => null,
        };

        if (parameter is null)
        {
            return null;
        }

        if (parameter.Modifiers.Count > 0
            || parameter.Default is not null
            || parameter.Type is not null)
        {
            return null;
        }

        return parameter;
    }

    private static bool HasIndexParameter(IMethodSymbol method)
    {
        // Enumerable.Where and Enumerable.Select both select the indexed
        // overload by the arity of the delegate they take.
        return method.Parameters[^1].Type is INamedTypeSymbol { TypeArguments.Length: 3 };
    }

    private static bool IsFilteredChain(ExpressionSyntax expression, SemanticModel semanticModel)
    {
        return semanticModel.GetOperation(expression) is IInvocationOperation operation
            && LinqFilteringOrderAnalyzer.IsOperationBeforeFiltering(operation.TargetMethod);
    }

    private static bool IsNullableCapable(ITypeSymbol type)
    {
        return type.IsReferenceType
            || type.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T;
    }

    private static bool IsSimpleProjection(
        ExpressionSyntax expression,
        SemanticModel semanticModel)
    {
        return expression switch
        {
            IdentifierNameSyntax => true,
            MemberAccessExpressionSyntax memberAccess
                when memberAccess.IsKind(SyntaxKind.SimpleMemberAccessExpression)
                    && semanticModel.GetSymbolInfo(memberAccess).Symbol
                        is IPropertySymbol or IFieldSymbol
                => IsSimpleProjection(memberAccess.Expression, semanticModel),
            _ => false,
        };
    }

    /// <summary>
    /// Replaces the occurrences of the filter's parameter with the projection.
    /// An occurrence that cannot be substituted, such as the operand of
    /// <c>nameof</c> or the target of an assignment, marks the rewrite as unsafe.
    /// </summary>
    private sealed class ParameterSubstitutionRewriter
        : CSharpSyntaxRewriter
    {
        private readonly SemanticModel _semanticModel;
        private readonly IParameterSymbol _parameter;
        private readonly ExpressionSyntax _replacement;

        public ParameterSubstitutionRewriter(
            SemanticModel semanticModel,
            IParameterSymbol parameter,
            ExpressionSyntax replacement)
        {
            _semanticModel = semanticModel;
            _parameter = parameter;
            _replacement = replacement;
        }

        public bool Failed { get; private set; }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (!SymbolEqualityComparer.Default.Equals(
                _semanticModel.GetSymbolInfo(node).Symbol,
                _parameter))
            {
                return base.VisitIdentifierName(node);
            }

            if (!IsReplaceable(node))
            {
                Failed = true;
                return node;
            }

            return _replacement.WithTriviaFrom(node);
        }

        private static bool IsReplaceable(IdentifierNameSyntax node)
        {
            foreach (var ancestor in node.Ancestors())
            {
                switch (ancestor)
                {
                    case AnonymousFunctionExpressionSyntax:
                        return true;

                    case InvocationExpressionSyntax
                    {
                        Expression: IdentifierNameSyntax { Identifier.Text: "nameof" },
                    }:
                        return false;

                    case AssignmentExpressionSyntax assignment
                        when assignment.Left.Span.Contains(node.Span):
                        return false;

                    case ArgumentSyntax { RefKindKeyword.RawKind: not 0 }:
                        return false;

                    case PrefixUnaryExpressionSyntax prefix
                        when prefix.IsKind(SyntaxKind.PreIncrementExpression)
                            || prefix.IsKind(SyntaxKind.PreDecrementExpression):
                        return false;

                    case PostfixUnaryExpressionSyntax postfix
                        when postfix.IsKind(SyntaxKind.PostIncrementExpression)
                            || postfix.IsKind(SyntaxKind.PostDecrementExpression):
                        return false;

                    case RefExpressionSyntax:
                        return false;
                }
            }

            return true;
        }
    }
}

