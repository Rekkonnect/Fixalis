// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Semantic;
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
public sealed class CancellationTokenNotPassedAnalyzer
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
        context.RegisterOperationAction(
            AnalyzeObjectCreation,
            OperationKind.ObjectCreation);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        var hasCTParameter = method.Parameters.Any(IsCancellationTokenType);

        if (!hasCTParameter)
        {
            return;
        }

        var ctArgument = FindCancellationTokenArgument(invocation);
        if (ctArgument is null || !IsDefaultToken(ctArgument))
        {
            return;
        }

        if (!HasAccessibleCancellationToken(context))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0020(GetArgumentLocation(ctArgument)));
    }

    private void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        var objectCreation = (IObjectCreationOperation)context.Operation;
        var constructor = objectCreation.Constructor;

        var hasCTParameter = constructor?.Parameters.Any(IsCancellationTokenType) is true;

        if (!hasCTParameter)
        {
            return;
        }

        var ctArgument = FindCancellationTokenArgument(objectCreation);
        if (ctArgument is null || !IsDefaultToken(ctArgument))
        {
            return;
        }

        if (!HasAccessibleCancellationToken(context))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0020(GetArgumentLocation(ctArgument)));
    }

    private static Location GetArgumentLocation(IArgumentOperation argument)
    {
        if (!argument.IsImplicit)
        {
            return argument.Value.Syntax.GetLocation();
        }

        return argument.Syntax switch
        {
            InvocationExpressionSyntax invocation => invocation.ArgumentList.GetLocation(),
            ObjectCreationExpressionSyntax creation => creation.ArgumentList?.GetLocation()
                ?? creation.Type.GetLocation(),
            _ => argument.Syntax.GetLocation(),
        };
    }

    private static IArgumentOperation? FindCancellationTokenArgument(IInvocationOperation invocation)
    {
        return invocation.Arguments.FirstOrDefault(IsCancellationTokenArgument);
    }

    private static IArgumentOperation? FindCancellationTokenArgument(IObjectCreationOperation objectCreation)
    {
        return objectCreation.Arguments.FirstOrDefault(IsCancellationTokenArgument);
    }

    private static bool IsCancellationTokenArgument(IArgumentOperation argument)
    {
        return argument.Parameter is { } parameter && IsCancellationTokenType(parameter);
    }

    private static bool IsDefaultToken(IArgumentOperation argument)
    {
        IOperation operation = argument.Value;
        while (operation is IConversionOperation conversion && conversion.IsImplicit)
        {
            operation = conversion.Operand;
        }

        return operation is IDefaultValueOperation;
    }

    private static bool IsCancellationTokenType(IParameterSymbol parameter)
    {
        return parameter.Type.ToDisplayString() == CancellationTokenMetadataName;
    }

    private static bool IsCancellationTokenType(ITypeSymbol type)
    {
        return type.ToDisplayString() == CancellationTokenMetadataName;
    }

    private static bool HasAccessibleCancellationToken(OperationAnalysisContext context)
    {
        var containingSymbol = context.ContainingSymbol;

        if (containingSymbol is IMethodSymbol method)
        {
            foreach (var parameter in method.Parameters)
            {
                if (IsCancellationTokenType(parameter.Type))
                {
                    return true;
                }
            }
        }

        foreach (var member in containingSymbol.ContainingType?.GetMembers() ?? [])
        {
            if (member is IFieldSymbol field &&
                IsCancellationTokenType(field.Type))
            {
                if (field.IsStatic || !containingSymbol.IsStatic)
                {
                    return true;
                }
            }

            if (member is IPropertySymbol prop &&
                IsCancellationTokenType(prop.Type))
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

