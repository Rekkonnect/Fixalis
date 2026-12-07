// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class StringComparisonMissingAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string StringComparisonFullName = "System.StringComparison";
    private const string StringComparerFullName = "System.StringComparer";

    private static readonly HashSet<string> s_comparedMethods =
    [
        nameof(string.Equals),
        nameof(string.StartsWith),
        nameof(string.EndsWith),
        nameof(string.IndexOf),
        nameof(string.Compare),
    ];

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeBinaryExpression,
            OperationKind.BinaryOperator);
        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
    }

    private void AnalyzeBinaryExpression(OperationAnalysisContext context)
    {
        var binaryOperation = (IBinaryOperation)context.Operation;

        if (binaryOperation.OperatorKind is not (BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals))
        {
            return;
        }

        if (binaryOperation.LeftOperand.Type is not { } leftType
            || binaryOperation.RightOperand.Type is not { } rightType)
        {
            return;
        }

        if (!IsStringType(leftType) && !IsStringType(rightType))
        {
            return;
        }

        var location = binaryOperation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0066(location));
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (!s_comparedMethods.Contains(method.Name) || !IsStringMethod(method))
        {
            return;
        }

        if (invocation.Instance is not null
            && invocation.Instance.Type is { } instanceType
            && !IsStringType(instanceType))
        {
            return;
        }

        if (invocation.Arguments.Any(static argument =>
        {
            var type = argument.Parameter?.Type;
            return type is not null
                && (type.ToDisplayString() == StringComparisonFullName
                    || type.ToDisplayString() == StringComparerFullName);
        }))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0066(location));
    }

    private static bool IsStringMethod(IMethodSymbol method)
    {
        var containingType = method.ContainingType;
        return containingType is { Name: nameof(String) }
            && containingType.ContainingNamespace.HasQualifiedName("System");
    }

    private static bool IsStringType(ITypeSymbol type)
    {
        return type is { Name: nameof(String), IsValueType: false }
            && type.ContainingNamespace.HasQualifiedName("System");
    }
}

