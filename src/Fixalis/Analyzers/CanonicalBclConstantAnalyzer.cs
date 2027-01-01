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
/// Reports allocations that recreate a canonical BCL constant with a focused
/// rule per constant: <c>FXL0061</c> for a zero <see cref="Guid"/>,
/// <c>FXL0116</c> for a zero <see cref="TimeSpan"/>, <c>FXL0117</c> for the Unix
/// epoch <see cref="DateTime"/> and <c>FXL0118</c> for an empty array.
/// </summary>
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

        if (IsZeroGuid(objectCreation))
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0061(GetTypeNameLocation(objectCreation)));
            return;
        }

        if (IsUnixEpochDateTime(objectCreation))
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0117(GetTypeNameLocation(objectCreation)));
        }
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;

        if (IsZeroTimeSpan(invocation))
        {
            // The zero argument is the value the canonical TimeSpan.Zero
            // replaces.
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0116(invocation.Arguments[0].Syntax.GetLocation()));
        }
    }

    private void AnalyzeArrayCreation(OperationAnalysisContext context)
    {
        var arrayCreation = (IArrayCreationOperation)context.Operation;

        if (IsEmptyArrayCreation(arrayCreation)
            && arrayCreation.Syntax is ArrayCreationExpressionSyntax arrayCreationSyntax)
        {
            // The element type name is the value Array.Empty<T>() replaces.
            var elementType = arrayCreationSyntax.Type.ElementType;
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0118(
                    elementType.GetLocation(),
                    elementType.ToString()));
        }
    }

    private static Location GetTypeNameLocation(IObjectCreationOperation objectCreation)
    {
        // An explicit creation has a type name token. An implicit target-typed
        // creation (new()) has none, so the whole expression is the proved
        // location.
        return objectCreation.Syntax is ObjectCreationExpressionSyntax explicitCreation
            ? explicitCreation.Type.GetLocation()
            : objectCreation.Syntax.GetLocation();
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
}

