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
public sealed class UnobservedTaskAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string TaskName = "Task";
    private const string ValueTaskName = "ValueTask";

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

        if (!IsTaskReturning(invocation.TargetMethod))
        {
            return;
        }

        if (IsObserved(invocation))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0068(location));
    }

    private static bool IsTaskReturning(IMethodSymbol method)
    {
        var returnType = method.ReturnType as INamedTypeSymbol;
        if (returnType is null || returnType.Name is not (TaskName or ValueTaskName))
        {
            return false;
        }

        return returnType.ContainingNamespace.HasQualifiedName("System.Threading.Tasks");
    }

    private static bool IsObserved(IInvocationOperation invocation)
    {
        var parent = invocation.Parent;

        return parent switch
        {
            IAwaitOperation => true,
            IReturnOperation => true,
            ISimpleAssignmentOperation => true,
            IDiscardOperation => true,
            IVariableInitializerOperation => true,
            _ => false,
        };
    }
}

