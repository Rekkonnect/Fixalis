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
public sealed class EmptyStringAllocationAnalyzer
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
    }

    private void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        if (context.Operation is not IObjectCreationOperation objectCreation)
        {
            return;
        }

        if (objectCreation.Type?.SpecialType != SpecialType.System_String)
        {
            return;
        }

        if (objectCreation.Arguments.Length != 1)
        {
            return;
        }

        if (!IsEmptyStringAllocation(objectCreation.Arguments[0].Value))
        {
            return;
        }

        var location = objectCreation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0038(location));
    }

    private static bool IsEmptyStringAllocation(IOperation value)
    {
        while (value is IConversionOperation conversion)
        {
            value = conversion.Operand;
        }

        return value switch
        {
            IArrayCreationOperation arrayCreation => HasZeroLength(arrayCreation),
            IInvocationOperation invocation => IsArrayEmptyInvocation(invocation),
            IPropertyReferenceOperation propertyReference => IsReadOnlySpanEmpty(propertyReference),
            _ => false,
        };
    }

    private static bool HasZeroLength(IArrayCreationOperation arrayCreation)
    {
        return arrayCreation.DimensionSizes.Length == 1
            && arrayCreation.DimensionSizes[0].ConstantValue is
            {
                HasValue: true,
                Value: 0,
            };
    }

    private static bool IsArrayEmptyInvocation(IInvocationOperation invocation)
    {
        return invocation.TargetMethod.Name == "Empty"
            && invocation.TargetMethod.ContainingType.SpecialType
                == SpecialType.System_Array;
    }

    private static bool IsReadOnlySpanEmpty(IPropertyReferenceOperation propertyReference)
    {
        var containingType = propertyReference.Property.ContainingType.OriginalDefinition;
        return propertyReference.Property.Name == "Empty"
            && containingType.Name == "ReadOnlySpan"
            && containingType.ContainingNamespace.ToDisplayString() == "System";
    }
}

