// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class UnmatchedTupleFieldNamesAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeConversion,
            OperationKind.Conversion);
        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;

        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter is null)
            {
                continue;
            }

            var sourceType = argument.Value.Type;
            var targetType = argument.Parameter.Type;

            if (sourceType is null || targetType is null)
            {
                continue;
            }

            if (!IsTupleType(sourceType) || !IsTupleType(targetType))
            {
                continue;
            }

            if (HasMismatchedFields(
                (INamedTypeSymbol)sourceType,
                (INamedTypeSymbol)targetType))
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0024(
                        argument.Syntax.GetLocation()));
                return;
            }
        }
    }

    private void AnalyzeConversion(OperationAnalysisContext context)
    {
        var conversion = (IConversionOperation)context.Operation;

        var sourceType = conversion.Operand.Type;
        var targetType = conversion.Type;

        if (sourceType is null || targetType is null)
        {
            return;
        }

        if (!IsTupleType(sourceType) || !IsTupleType(targetType))
        {
            return;
        }

        // An explicit tuple cast is the documented way to state that the
        // field names are intentionally being reinterpreted.
        if (conversion.Syntax is CastExpressionSyntax)
        {
            return;
        }

        if (HasMismatchedFields((INamedTypeSymbol)sourceType, (INamedTypeSymbol)targetType))
        {
            var location = conversion.Syntax.GetLocation();
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0024(location));
        }
    }

    private static bool IsTupleType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType)
        {
            return false;
        }

        return namedType.IsTupleType;
    }

    private static bool HasMismatchedFields(
        INamedTypeSymbol sourceTuple,
        INamedTypeSymbol targetTuple)
    {
        var sourceFields = sourceTuple.TupleElements;
        var targetFields = targetTuple.TupleElements;

        if (sourceFields.Length != targetFields.Length)
        {
            return false;
        }

        if (sourceFields.Length == 0)
        {
            return false;
        }

        bool anySourceNamed = false;
        bool anyTargetNamed = false;

        for (int i = 0; i < sourceFields.Length; i++)
        {
            var sourceName = sourceFields[i].Name;
            var targetName = targetFields[i].Name;

            if (!string.IsNullOrEmpty(sourceName) && !sourceName.StartsWith("Item"))
            {
                anySourceNamed = true;
            }

            if (!string.IsNullOrEmpty(targetName) && !targetName.StartsWith("Item"))
            {
                anyTargetNamed = true;
            }
        }

        if (!anySourceNamed || !anyTargetNamed)
        {
            return false;
        }

        for (int i = 0; i < sourceFields.Length; i++)
        {
            var sourceName = sourceFields[i].Name;
            var targetName = targetFields[i].Name;

            if (!string.IsNullOrEmpty(sourceName) && !sourceName.StartsWith("Item") &&
                !string.IsNullOrEmpty(targetName) && !targetName.StartsWith("Item"))
            {
                if (sourceName != targetName)
                {
                    return true;
                }
            }
        }

        return false;
    }
}

