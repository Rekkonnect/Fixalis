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
public sealed class StructParameterMutationWithoutRefAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
        context.RegisterOperationAction(
            AnalyzePropertyReference,
            OperationKind.PropertyReference);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var instance = invocation.Instance;
        if (instance is null)
        {
            return;
        }

        if (instance is not IParameterReferenceOperation paramRef)
        {
            return;
        }

        var parameter = paramRef.Parameter;
        if (parameter.RefKind != RefKind.None)
        {
            return;
        }

        if (!parameter.Type.IsValueType)
        {
            return;
        }

        if (parameter.Type is not INamedTypeSymbol { TypeKind: TypeKind.Struct })
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0040(location));
    }

    private void AnalyzePropertyReference(OperationAnalysisContext context)
    {
        if (context.Operation is not IPropertyReferenceOperation propertyRef)
        {
            return;
        }

        if (propertyRef.Instance is null)
        {
            return;
        }

        if (propertyRef.Instance is not IParameterReferenceOperation paramRef)
        {
            return;
        }

        var parameter = paramRef.Parameter;
        if (parameter.RefKind != RefKind.None)
        {
            return;
        }

        if (!parameter.Type.IsValueType)
        {
            return;
        }

        if (parameter.Type is not INamedTypeSymbol { TypeKind: TypeKind.Struct })
        {
            return;
        }

        var setMethod = propertyRef.Property.SetMethod;
        if (setMethod is not null)
        {
            var location = propertyRef.Syntax.GetLocation();
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0040(location));
        }
    }
}

