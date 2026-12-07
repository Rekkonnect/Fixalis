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
public sealed class TaskCompletionSourceContinuationsAnalyzer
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

        if (!IsTaskCompletionSourceType(objectCreation.Type))
        {
            return;
        }

        if (HasRunContinuationsAsynchronously(objectCreation))
        {
            return;
        }

        Report(context, objectCreation.Syntax);
    }

    private static bool IsTaskCompletionSourceType(ITypeSymbol? type)
    {
        return type is INamedTypeSymbol namedType
            && namedType.Name == "TaskCompletionSource"
            && namedType.ContainingNamespace.ToDisplayString()
                == "System.Threading.Tasks";
    }

    private static bool HasRunContinuationsAsynchronously(IObjectCreationOperation objectCreation)
    {
        foreach (var argument in objectCreation.Arguments)
        {
            if (argument.Value.ConstantValue is not { HasValue: true } constantValue)
            {
                continue;
            }

            if (constantValue.Value is int intValue
                && intValue == (int)TaskCreationOptions.RunContinuationsAsynchronously)
            {
                return true;
            }

            if (constantValue.Value is TaskCreationOptions options
                && options == TaskCreationOptions.RunContinuationsAsynchronously)
            {
                return true;
            }
        }

        return false;
    }

    private static void Report(OperationAnalysisContext context, SyntaxNode node)
    {
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0065(node.GetLocation()));
    }
}

