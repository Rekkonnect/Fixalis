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
public sealed class CountVsAnyAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeBinary,
            OperationKind.BinaryOperator);
    }

    private void AnalyzeBinary(OperationAnalysisContext context)
    {
        var binary = (IBinaryOperation)context.Operation;

        if (!TryGetCountedSource(binary, out var source))
        {
            return;
        }

        // Enumerable.Count() on an array or a type with a readable Count/Length
        // member walks the whole sequence for no benefit. IQueryable is excluded
        // because its Count() is translated by the provider.
        if (IsArrayOrCollection(source.Type))
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0063(binary.Syntax.GetLocation()));
        }
    }

    private static bool TryGetCountedSource(
        IBinaryOperation binary,
        out IOperation source)
    {
        source = default!;

        if (IsCountCall(binary.LeftOperand, out var leftSource))
        {
            if (IsReplaceableZeroComparison(binary.OperatorKind, binary.RightOperand))
            {
                source = leftSource;
                return true;
            }
        }

        if (IsCountCall(binary.RightOperand, out var rightSource))
        {
            if (IsReplaceableZeroComparison(binary.OperatorKind, binary.LeftOperand))
            {
                source = rightSource;
                return true;
            }
        }

        return false;
    }

    // Count() > 0, Count() >= 1, Count() != 0, Count() == 0, Count() < 1 and
    // Count() <= 0 are all replaceable by Any(). Count() > 1 and Count() >= 0
    // are not.
    private static bool IsReplaceableZeroComparison(
        BinaryOperatorKind operatorKind,
        IOperation otherOperand)
    {
        if (otherOperand.ConstantValue is not { HasValue: true, Value: int value })
        {
            return false;
        }

        return operatorKind switch
        {
            BinaryOperatorKind.GreaterThan => value is 0,
            BinaryOperatorKind.GreaterThanOrEqual => value is 1,
            BinaryOperatorKind.LessThan => value is 1,
            BinaryOperatorKind.LessThanOrEqual => value is 0,
            BinaryOperatorKind.Equals => value is 0,
            BinaryOperatorKind.NotEquals => value is 0,
            _ => false,
        };
    }

    private static bool IsCountCall(IOperation operation, out IOperation source)
    {
        source = default!;

        if (operation is not IInvocationOperation invocation)
        {
            return false;
        }

        if (invocation.TargetMethod.Name is not "Count")
        {
            return false;
        }

        if (invocation.Arguments.Length is not 1)
        {
            return false;
        }

        source = UnwrapConversions(invocation.Arguments[0].Value);
        return true;
    }
    private static IOperation UnwrapConversions(IOperation operation)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    private static bool IsArrayOrCollection(ITypeSymbol? type)
    {
        if (type is IArrayTypeSymbol)
        {
            return true;
        }

        if (type is not INamedTypeSymbol namedType)
        {
            return false;
        }

        if (IsQueryable(namedType))
        {
            return false;
        }

        return HasReadableCountMember(namedType);
    }

    private static bool IsQueryable(INamedTypeSymbol namedType)
    {
        return namedType.Name is "IQueryable" or "IQueryable`1"
            || namedType.AllInterfaces.Any(
                static i => i.Name == "IQueryable"
                    && i.ContainingNamespace.ToDisplayString() == "System.Linq");
    }

    private static bool HasReadableCountMember(INamedTypeSymbol namedType)
    {
        return namedType.GetMembers("Count").OfType<IPropertySymbol>()
            .Any(static property => property.IsReadOnly && property.Type.SpecialType
                is SpecialType.System_Int32 or SpecialType.System_Int64);
    }
}

