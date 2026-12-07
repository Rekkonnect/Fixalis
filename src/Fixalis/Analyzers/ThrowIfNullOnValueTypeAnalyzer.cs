// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ThrowIfNullOnValueTypeAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeInvocation,
            SyntaxKind.InvocationExpression);
    }

    private void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        var symbolInfo = context.SemanticModel.GetSymbolInfo(
            invocation,
            context.CancellationToken);
        if (symbolInfo.Symbol is not IMethodSymbol method)
        {
            return;
        }

        if (!IsArgumentNullExceptionThrowIfNull(method))
        {
            return;
        }

        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count == 0)
        {
            return;
        }

        var argumentType = context.SemanticModel.GetTypeInfo(
            arguments[0].Expression,
            context.CancellationToken).Type;
        if (!IsIneffectiveValueType(argumentType))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0060(invocation.GetLocation()));
    }

    private static bool IsArgumentNullExceptionThrowIfNull(IMethodSymbol method)
    {
        return method.IsStatic
            && method.Name == "ThrowIfNull"
            && method.ContainingType is
            {
                Name: "ArgumentNullException",
            } containingType
            && containingType.ContainingNamespace.ToDisplayString() == "System";
    }

    private static bool IsIneffectiveValueType(ITypeSymbol? type)
    {
        if (type is null || !type.IsValueType)
        {
            return false;
        }

        return type.OriginalDefinition.SpecialType
            != SpecialType.System_Nullable_T;
    }
}

