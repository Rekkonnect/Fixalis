// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers.DiagnosticHelpers;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Tests.Analyzers.DiagnosticReporting;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
#pragma warning disable RS1036 // Specify analyzer banned API enforcement setting
#pragma warning disable RS1041 // Compiler extensions should be implemented in assemblies targeting netstandard2.0
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EveryInvocationAnalyzer : CSharpDiagnosticAnalyzer
#pragma warning restore RS1041 // Compiler extensions should be implemented in assemblies targeting netstandard2.0
#pragma warning restore RS1036 // Specify analyzer banned API enforcement setting
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
{
    protected override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxltDiagnosticDescriptorStorage>.Instance;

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
    }

    private void AnalyzeInvocation(
        OperationAnalysisContext context)
    {
        var invocation = context.Operation as IInvocationOperation;
        if (invocation is null)
        {
            return;
        }

        var node = invocation.Syntax;

        var location = NodeSpanHelpers.GetInvocationOnlyLocation(node);
        var diagnostic = TestDiagnosticsFactory.CreateFXLT0010(location);
        context.ReportDiagnostic(diagnostic);
    }
}

