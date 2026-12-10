// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class LinqFilteringOrderAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private static readonly HashSet<string> ExpensiveOperations = new()
    {
        "OrderBy", "OrderByDescending", "GroupBy", "GroupByDescending",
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

        if (!IsLinqMethod(instanceInvocation.TargetMethod))
        {
            return;
        }

        if (ExpensiveOperations.Contains(instanceInvocation.TargetMethod.Name))
        {
            var location = invocation.Syntax.GetLocation();
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0048(location));
        }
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
        // and EF's translation is explicitly out of scope for this rule.
        return method.ContainingType?.ToDisplayString()
            is "System.Linq.Enumerable";
    }
}

