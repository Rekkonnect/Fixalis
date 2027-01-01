// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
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
public sealed class PreferIsNullAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeBinaryExpression,
            OperationKind.BinaryOperator);
    }

    private void AnalyzeBinaryExpression(OperationAnalysisContext context)
    {
        var binaryOperation = (IBinaryOperation)context.Operation;

        if (binaryOperation.OperatorKind is not (BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals))
        {
            return;
        }

        var leftIsNull = binaryOperation.LeftOperand.ConstantValue.HasValue
            && binaryOperation.LeftOperand.ConstantValue.Value is null;
        var rightIsNull = binaryOperation.RightOperand.ConstantValue.HasValue
            && binaryOperation.RightOperand.ConstantValue.Value is null;

        if (!leftIsNull && !rightIsNull)
        {
            return;
        }

        var nonNullOperand = leftIsNull
            ? binaryOperation.RightOperand
            : binaryOperation.LeftOperand;

        // `is null` is a reference/pattern check. It cannot replace `== null` on
        // a nullable value type without changing the expression's meaning.
        if (nonNullOperand.Type is null
            || nonNullOperand.Type.IsValueType
            || nonNullOperand.Type.TypeKind == TypeKind.Dynamic)
        {
            return;
        }

        // An overload that gives null some other meaning is abuse and does not
        // earn silence, but the report must say that the operator is overloaded
        // so the rewrite is not presented as an exact equivalence.
        bool overloaded = binaryOperation.OperatorMethod is { } operatorMethod
            && !IsNullSafeEqualityOperator(operatorMethod);

        var location = binaryOperation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0019(
                location,
                overloaded ? OverloadedOperatorNote : string.Empty));
    }

    private const string OverloadedOperatorNote =
        "; this operator is overloaded, so 'is null' checks for null directly instead of calling the overload";

    private static bool IsNullSafeEqualityOperator(IMethodSymbol method)
    {
        // String and delegate equality are null-safe and behave the same as
        // `is null`, so they keep the plain message.
        return method.ContainingType.SpecialType
            is SpecialType.System_String
                or SpecialType.System_Delegate
                or SpecialType.System_MulticastDelegate;
    }
}
