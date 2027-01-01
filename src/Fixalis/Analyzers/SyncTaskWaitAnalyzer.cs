// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Runtime.CompilerServices;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
public sealed class SyncTaskWaitAnalyzer
    : CSharpTaskWaitDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        RegisterNodeActions(context);
    }

    private void RegisterNodeActions(AnalysisContext context)
    {
        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);

        context.RegisterOperationAction(
            AnalyzePropertyReference,
            OperationKind.PropertyReference);
    }

    private void AnalyzeInvocation(
        OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var targetMethod = invocation.TargetMethod;
        var node = invocation.Syntax;

        if (IsTaskWait(targetMethod))
        {
            ReportBlockingRead(context, node, nameof(Task.Wait));
            return;
        }

        // awaitable.GetAwaiter().GetResult() blocks the calling thread and is
        // only reported where the surrounding method can await instead.
        if (IsAwaiterGetResult(targetMethod)
            && IsInAwaitableContext(context.Operation.SemanticModel, node, context.CancellationToken))
        {
            ReportBlockingRead(context, node, nameof(TaskAwaiter.GetResult));
        }
    }

    private void AnalyzePropertyReference(
        OperationAnalysisContext context)
    {
        if (context.Operation is not IPropertyReferenceOperation propertyReference)
        {
            return;
        }

        if (!IsBlockingResultProperty(propertyReference))
        {
            return;
        }

        var node = propertyReference.Syntax;
        if (!IsInAwaitableContext(context.Operation.SemanticModel, node, context.CancellationToken))
        {
            return;
        }

        ReportBlockingRead(context, node, nameof(Task<int>.Result));
    }

    private static void ReportBlockingRead(
        OperationAnalysisContext context,
        SyntaxNode node,
        string memberName)
    {
        var diagnostic = DiagnosticsFactory.CreateFXL0001(node.GetLocation(), memberName);
        ReportDiagnostic(context, diagnostic);
    }
}

