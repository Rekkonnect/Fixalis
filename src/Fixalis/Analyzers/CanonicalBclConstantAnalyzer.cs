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
public sealed class CanonicalBclConstantAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeObjectCreation,
            OperationKind.ObjectCreation);
        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
        context.RegisterOperationAction(
            AnalyzeArrayCreation,
            OperationKind.ArrayCreation);
    }

    private void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        var objectCreation = (IObjectCreationOperation)context.Operation;

        if (IsZeroGuid(objectCreation)
            || IsUnixEpochDateTime(objectCreation))
        {
            Report(context, objectCreation.Syntax);
        }
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;

        if (IsZeroTimeSpan(invocation))
        {
            Report(context, invocation.Syntax);
        }
    }

    private void AnalyzeArrayCreation(OperationAnalysisContext context)
    {
        var arrayCreation = (IArrayCreationOperation)context.Operation;

        if (IsEmptyArrayCreation(arrayCreation))
        {
            Report(context, arrayCreation.Syntax);
        }
    }

    private static bool IsZeroGuid(IObjectCreationOperation objectCreation)
    {
        if (objectCreation.Type?.ToDisplayString() != "System.Guid")
        {
            return false;
        }

        // The parameterless constructor is the all-zero Guid. The (ulong, ulong)
        // and (uint, uint, ushort, ushort, byte[]) constructors are not canonical
        // constants and are left alone.
        return objectCreation.Arguments.Length is 0;
    }

    private static bool IsZeroTimeSpan(IInvocationOperation invocation)
    {
        var method = invocation.TargetMethod;
        if (method.Name is not (
            "FromDays"
            or "FromHours"
            or "FromMilliseconds"
            or "FromMinutes"
            or "FromSeconds"
            or "FromTicks"))
        {
            return false;
        }

        if (method.ContainingType?.ToDisplayString() != "System.TimeSpan")
        {
            return false;
        }

        if (invocation.Arguments.Length is not 1)
        {
            return false;
        }

        var constantValue = invocation.Arguments[0].Value.ConstantValue;
        if (!constantValue.HasValue)
        {
            return false;
        }

        return constantValue.Value is 0 or 0L or 0D or 0M;
    }

    private static bool IsUnixEpochDateTime(IObjectCreationOperation objectCreation)
    {
        if (objectCreation.Type?.ToDisplayString() != "System.DateTime")
        {
            return false;
        }

        if (objectCreation.Arguments.Length is not 3)
        {
            return false;
        }

        return IsConstantInt32(objectCreation.Arguments[0].Value, 1970)
            && IsConstantInt32(objectCreation.Arguments[1].Value, 1)
            && IsConstantInt32(objectCreation.Arguments[2].Value, 1);
    }

    private static bool IsConstantInt32(IOperation operation, int expected)
    {
        operation = UnwrapConversions(operation);

        return operation.ConstantValue is
        {
            HasValue: true,
            Value: int value,
        }
            && value == expected;
    }

    private static bool IsEmptyArrayCreation(IArrayCreationOperation arrayCreation)
    {
        if (arrayCreation.DimensionSizes.Length is not 1)
        {
            return false;
        }

        return arrayCreation.DimensionSizes[0].ConstantValue is
        {
            HasValue: true,
            Value: 0,
        };
    }

    private static IOperation UnwrapConversions(IOperation operation)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    private static void Report(OperationAnalysisContext context, SyntaxNode node)
    {
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0061(node.GetLocation()));
    }
}

