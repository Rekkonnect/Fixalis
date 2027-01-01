// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports a filter that runs after the sequence it filters has already been
/// transformed. The canonical order is filter, then transform, then group, then
/// output, so a <c>Where</c> call that follows a projection, a sort, a grouping
/// or another sequence-wide operation does work that filtering first would have
/// avoided.
/// <para>
/// The rule is a performance rule: the filtered results are identical for both
/// orders. It deliberately stays silent on a chain whose operators resolve to
/// <c>System.Linq.Queryable</c>. A query provider translates the expression
/// tree to its own language and emits the same query for either order, so the
/// provider's optimizer is not this rule's business. On a chain that is
/// definitely a plain <see cref="System.Collections.Generic.IEnumerable{T}"/>,
/// the report stands; a runtime that might reorder the work anyway is not a
/// reason to suppress it.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class LinqFilteringOrderAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// The operations whose work is wasted when the filter that follows them
    /// could have rejected the elements first. <c>Select</c> is the transform in
    /// the canonical filter-then-transform order; the rest reorder, group,
    /// deduplicate, reverse or trim the sequence before the filter runs.
    /// </summary>
    private static readonly HashSet<string> OperationsBeforeFiltering = new()
    {
        "Select",
        "OrderBy", "OrderByDescending", "ThenBy", "ThenByDescending",
        "GroupBy", "GroupByDescending",
        "Distinct", "Reverse", "SkipWhile", "TakeWhile"
    };

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (method.Name != "Where")
        {
            return;
        }

        if (!IsLinqMethod(method))
        {
            return;
        }

        var instance = GetInstance(invocation);
        if (instance is not IInvocationOperation instanceInvocation)
        {
            return;
        }

        if (!IsOperationBeforeFiltering(instanceInvocation.TargetMethod))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0048(location));
    }

    /// <summary>
    /// Determines whether the method does work that the filter following it
    /// could have avoided. Only <c>System.Linq.Enumerable</c> operators qualify,
    /// so a chain built on <c>System.Linq.Queryable</c> is never reported.
    /// </summary>
    internal static bool IsOperationBeforeFiltering(IMethodSymbol method)
    {
        return method.ContainingType?.ToDisplayString() is "System.Linq.Enumerable"
            && OperationsBeforeFiltering.Contains(method.Name);
    }

    private static IOperation? GetInstance(IInvocationOperation invocation)
    {
        if (invocation.Instance is not null)
        {
            return invocation.Instance;
        }

        if (!invocation.TargetMethod.IsExtensionMethod
            || invocation.Arguments.Length == 0
            || invocation.Syntax is not InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax memberAccess,
            })
        {
            return null;
        }

        var receiver = invocation.Arguments[0].Value;
        while (receiver is IConversionOperation conversion)
        {
            receiver = conversion.Operand;
        }

        // A static invocation such as Enumerable.Where(Enumerable.OrderBy(...), ...)
        // also exposes the receiver as the first argument. Only treat the receiver
        // as an instance when it is the member access target of the invocation.
        if (memberAccess.Expression.Span != receiver.Syntax.Span)
        {
            return null;
        }

        return receiver;
    }

    private static bool IsLinqMethod(IMethodSymbol method)
    {
        // A query provider translates the expression tree to its own language.
        // Reordering Queryable operators does not necessarily filter earlier,
        // and EF's translation is explicitly out of scope for this rule. Only
        // Enumerable operators are reported, which also guarantees that the
        // filtered sequence is a plain IEnumerable rather than an IQueryable.
        return method.ContainingType?.ToDisplayString()
            is "System.Linq.Enumerable";
    }
}

