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
public sealed class ApmPatternCanBeModernizedAnalyzer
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
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        if (!IsApmMethod(method))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0046(location));
    }

    private static bool IsApmMethod(IMethodSymbol method)
    {
        if (method.Name.StartsWith("Begin", StringComparison.Ordinal))
        {
            return IsBeginMethod(method);
        }

        if (method.Name.StartsWith("End", StringComparison.Ordinal))
        {
            return IsEndMethod(method);
        }

        return false;
    }

    private static bool IsBeginMethod(IMethodSymbol method)
    {
        if (!IsAsyncResult(method.ReturnType))
        {
            return false;
        }

        string endMethodName = "End" + method.Name["Begin".Length..];
        return EnumerateMethods(method.ContainingType, endMethodName)
            .Any(static endMethod =>
                endMethod.Parameters.Length > 0
                && IsAsyncResult(endMethod.Parameters[0].Type));
    }

    private static bool IsEndMethod(IMethodSymbol method)
    {
        if (method.Parameters.Length == 0
            || !IsAsyncResult(method.Parameters[0].Type))
        {
            return false;
        }

        string beginMethodName = "Begin" + method.Name["End".Length..];
        return EnumerateMethods(method.ContainingType, beginMethodName)
            .Any(static beginMethod => IsAsyncResult(beginMethod.ReturnType));
    }

    private static IEnumerable<IMethodSymbol> EnumerateMethods(
        INamedTypeSymbol containingType,
        string methodName)
    {
        for (var currentType = containingType;
            currentType is not null;
            currentType = currentType.BaseType)
        {
            foreach (var method in currentType.GetMembers(methodName).OfType<IMethodSymbol>())
            {
                yield return method;
            }
        }
    }

    private static bool IsAsyncResult(ITypeSymbol type)
    {
        return type.ToDisplayString() == "System.IAsyncResult";
    }
}

