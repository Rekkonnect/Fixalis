// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
public sealed class SyncTaskWaitReferenceAnalyzer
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
            OperationKind.MethodReference);
    }

    private void AnalyzeInvocation(
        OperationAnalysisContext context)
    {
        if (context.Operation is not IMethodReferenceOperation reference)
        {
            return;
        }

        var targetMethod = reference.Method;
        var node = reference.Syntax;
        Contract.Assert(node is not null);

        if (IsTaskWait(targetMethod))
        {
            ReportBlockingReference(context, node!, nameof(Task.Wait));
            return;
        }

        // A GetAwaiter().GetResult method group blocks when invoked and is only
        // reported where the surrounding method can await instead.
        if (IsAwaiterGetResult(targetMethod)
            && IsInAwaitableContext(context.Operation.SemanticModel, node!, context.CancellationToken))
        {
            ReportBlockingReference(context, node!, nameof(TaskAwaiter.GetResult));
        }
    }

    private static void ReportBlockingReference(
        OperationAnalysisContext context,
        SyntaxNode node,
        string memberName)
    {
        var diagnostic = DiagnosticsFactory.CreateFXL0002(node.GetLocation(), memberName);
        ReportDiagnostic(context, diagnostic);
    }
}

