// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers.DiagnosticHelpers;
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

        if (!HasSingleAccessibleCancellationToken(context, invocation, ctArgument))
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

        if (!HasSingleAccessibleCancellationToken(context, objectCreation, ctArgument))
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
        return CancellationTokenDiscovery.IsCancellationTokenType(parameter.Type);
    }

    /// <summary>
    /// A token is only worth passing when exactly one of them is reachable.
    /// Several reachable tokens mean the choice belongs to the application, so
    /// the call site stays silent.
    /// </summary>
    private static bool HasSingleAccessibleCancellationToken(
        OperationAnalysisContext context,
        IOperation operation,
        IArgumentOperation argument)
    {
        var semanticModel = operation.SemanticModel;
        if (semanticModel is null)
        {
            return false;
        }

        // An omitted optional argument carries the location of the call, not of
        // an argument, so the lookup starts at the enclosing expression.
        int position = argument.IsImplicit
            ? operation.Syntax.SpanStart
            : argument.Value.Syntax.SpanStart;

        return CancellationTokenDiscovery.FindSingleCandidate(
            semanticModel,
            position,
            context.CancellationToken) is not null;
    }
}

