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
public sealed class CancellationTokenNotPassedAnalyzerEpic10
    : FixalisDiagnosticAnalyzer
{
    private const string CancellationTokenMetadataName = "System.Threading.CancellationToken";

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

        var hasCTParameter = method.Parameters.Any(p =>
            p.Type.ToDisplayString() == CancellationTokenMetadataName);

        if (!hasCTParameter)
        {
            return;
        }

        var ctArgument = FindCancellationTokenArgument(invocation);
        if (ctArgument is null)
        {
            return;
        }

        if (!IsDefaultToken(ctArgument))
        {
            return;
        }

        if (!HasAccessibleCancellationToken(context))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0042(location));
    }

    private static IArgumentOperation? FindCancellationTokenArgument(IInvocationOperation invocation)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter?.Type.ToDisplayString() == CancellationTokenMetadataName)
            {
                return argument;
            }
        }

        return null;
    }

    private static bool IsDefaultToken(IArgumentOperation argument)
    {
        IOperation operation = argument.Value;
        while (operation is IConversionOperation conversion && conversion.IsImplicit)
        {
            operation = conversion.Operand;
        }

        return operation switch
        {
            IDefaultValueOperation => true,
            ILiteralOperation literal => literal.ConstantValue.HasValue && literal.ConstantValue.Value is null,
            _ => false
        };
    }

    private static bool HasAccessibleCancellationToken(OperationAnalysisContext context)
    {
        var containingSymbol = context.ContainingSymbol;

        if (containingSymbol is IMethodSymbol method)
        {
            foreach (var parameter in method.Parameters)
            {
                if (parameter.Type.ToDisplayString() == CancellationTokenMetadataName)
                {
                    return true;
                }
            }
        }

        if (containingSymbol?.ContainingType is not { } containingType)
        {
            return false;
        }

        foreach (var member in containingType.GetMembers())
        {
            if (member is IFieldSymbol field &&
                field.Type.ToDisplayString() == CancellationTokenMetadataName)
            {
                if (field.IsStatic || !containingSymbol.IsStatic)
                {
                    return true;
                }
            }

            if (member is IPropertySymbol prop &&
                prop.Type.ToDisplayString() == CancellationTokenMetadataName)
            {
                if (prop.IsStatic || !containingSymbol.IsStatic)
                {
                    return true;
                }
            }
        }

        return false;
    }
}

