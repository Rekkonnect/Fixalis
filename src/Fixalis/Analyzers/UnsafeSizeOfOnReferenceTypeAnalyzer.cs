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
public sealed class UnsafeSizeOfOnReferenceTypeAnalyzer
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
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (method.Name != "SizeOf")
        {
            return;
        }

        var containingType = method.ContainingType;
        if (containingType.Name != "Unsafe")
        {
            return;
        }

        if (containingType.ToDisplayString() != "System.Runtime.CompilerServices.Unsafe")
        {
            return;
        }

        if (!method.IsGenericMethod)
        {
            return;
        }

        // A generic method always has at least one type argument.
        var typeArgument = method.TypeArguments[0];

        // This reports reference type arguments and type parameters without a
        // struct/unmanaged constraint, because both can be a reference at
        // runtime. The paired code fix offers IntPtr.Size only when the argument
        // is provably a reference type; the unconstrained type parameter stays
        // report-only, because its runtime instantiation decides the value.
        if (!typeArgument.IsValueType)
        {
            var location = invocation.Syntax.GetLocation();
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0041(location));
        }
    }
}

