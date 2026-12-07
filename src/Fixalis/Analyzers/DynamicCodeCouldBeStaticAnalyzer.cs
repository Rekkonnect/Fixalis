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
public sealed class DynamicCodeCouldBeStaticAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeDynamicOperation,
            OperationKind.DynamicInvocation,
            OperationKind.DynamicMemberReference);
    }

    private void AnalyzeDynamicOperation(OperationAnalysisContext context)
    {
        if (context.Operation is IDynamicMemberReferenceOperation
            { Parent: IDynamicInvocationOperation })
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0028(context.Operation.Syntax.GetLocation()));
    }
}

