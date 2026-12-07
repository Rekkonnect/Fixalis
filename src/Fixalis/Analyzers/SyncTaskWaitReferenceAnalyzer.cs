// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Diagnostics.Contracts;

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
        var invocation = context.Operation as IMethodReferenceOperation;
        if (invocation is null)
        {
            return;
        }

        var targetMethod = invocation.Method;
        if (!IsTaskWait(targetMethod))
        {
            return;
        }

        var node = invocation.Syntax;
        Contract.Assert(node is not null);

        var diagnostic = DiagnosticsFactory.CreateFXL0002(node!);
        ReportDiagnostic(context, diagnostic);
    }
}

