// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Collections.Immutable;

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
        var pair = ApmPair.TryResolve(invocation.TargetMethod);

        if (pair is null)
        {
            return;
        }

        var decision = ApmConversion.Classify(pair);
        var properties = ImmutableDictionary.CreateBuilder<string, string?>();
        properties[ApmConversion.ConversionPropertyKey] = decision.Kind;

        if (decision.Reason is not null)
        {
            properties[ApmConversion.ReasonPropertyKey] = decision.Reason;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0046(location, properties.ToImmutable()));
    }
}

/// <summary>
/// A resolved Begin/End pair. Either member can be the one the diagnostic
/// reports on; the other one is discovered by name in the same type hierarchy.
/// </summary>
public sealed class ApmPair
{
    private ApmPair(IMethodSymbol beginMethod, IMethodSymbol endMethod, bool reportedOnBegin)
    {
        BeginMethod = beginMethod;
        EndMethod = endMethod;
        ReportedOnBegin = reportedOnBegin;
    }

    public IMethodSymbol BeginMethod { get; }

    public IMethodSymbol EndMethod { get; }

    /// <summary>
    /// Whether the invocation that produced this pair is the Begin or the End
    /// call. A diagnostic is reported for both members of a pair.
    /// </summary>
    public bool ReportedOnBegin { get; }

    public IMethodSymbol ReportedMethod => ReportedOnBegin ? BeginMethod : EndMethod;

    /// <summary>
    /// The parameters the caller passes to Begin, without the trailing
    /// <c>AsyncCallback</c> and state arguments.
    /// </summary>
    public IEnumerable<IParameterSymbol> BeginOwnParameters
        => BeginMethod.Parameters.Take(Math.Max(0, BeginMethod.Parameters.Length - 2));

    public static ApmPair? TryResolve(IMethodSymbol method)
    {
        if (method.Name.StartsWith("Begin", StringComparison.Ordinal))
        {
            var beginMethod = method;
            if (!IsBeginMethod(beginMethod))
            {
                return null;
            }

            return new ApmPair(beginMethod, FindEndMethod(beginMethod), true);
        }

        if (method.Name.StartsWith("End", StringComparison.Ordinal))
        {
            var endMethod = method;
            if (!IsEndMethod(endMethod))
            {
                return null;
            }

            return new ApmPair(FindBeginMethod(endMethod), endMethod, false);
        }

        return null;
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

    private static IMethodSymbol FindEndMethod(IMethodSymbol beginMethod)
    {
        string endMethodName = "End" + beginMethod.Name["Begin".Length..];
        return EnumerateMethods(beginMethod.ContainingType, endMethodName)
            .First(static endMethod =>
                endMethod.Parameters.Length > 0
                && IsAsyncResult(endMethod.Parameters[0].Type));
    }

    private static IMethodSymbol FindBeginMethod(IMethodSymbol endMethod)
    {
        string beginMethodName = "Begin" + endMethod.Name["End".Length..];
        return EnumerateMethods(endMethod.ContainingType, beginMethodName)
            .First(static beginMethod => IsAsyncResult(beginMethod.ReturnType));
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

    internal static bool IsAsyncResult(ITypeSymbol type)
    {
        return type.ToDisplayString() == "System.IAsyncResult";
    }
}

/// <summary>
/// The conversion decision for one Begin/End pair, and the reason a pair is
/// report-only. The matrix these tokens come from is
/// <c>docs/product/apm-conversion-cases.md</c>.
/// </summary>
public sealed class ApmConversionDecision(string kind, string? reason)
{
    public string Kind { get; } = kind;

    public string? Reason { get; } = reason;

    public bool IsConvertible => Kind is not ApmConversion.ReportOnly;
}

/// <summary>
/// Classifies a Begin/End pair as directly convertible, augmentable in the
/// solution, or report-only. The code fix reuses this classification; the
/// analyzer attaches it to the diagnostic properties.
/// </summary>
public static class ApmConversion
{
    public const string ConversionPropertyKey = "Fixalis.Apm.Conversion";

    public const string ReasonPropertyKey = "Fixalis.Apm.Reason";

    public const string Direct = "direct";

    public const string Augment = "augment";

    public const string ReportOnly = "report-only";

    public const string InterfaceContractReason = "interface-contract";

    public const string ExternalTypeReason = "external-type";

    public const string SplitPairReason = "split-pair";

    public const string UnsupportedSignatureReason = "unsupported-begin-signature";

    private static readonly ApmConversionDecision DirectDecision = new(Direct, null);

    private static readonly ApmConversionDecision AugmentDecision = new(Augment, null);

    public static ApmConversionDecision Classify(ApmPair pair)
    {
        var beginMethod = pair.BeginMethod;
        var containingType = beginMethod.ContainingType;

        if (containingType.TypeKind is TypeKind.Delegate)
        {
            return pair.BeginOwnParameters.Count() <= 3
                ? DirectDecision
                : new ApmConversionDecision(ReportOnly, UnsupportedSignatureReason);
        }

        int ownParameterCount = beginMethod.Parameters.Length - 2;
        if (beginMethod.IsGenericMethod || ownParameterCount is < 0 or > 3)
        {
            return new ApmConversionDecision(ReportOnly, UnsupportedSignatureReason);
        }

        if (containingType.TypeKind is TypeKind.Interface)
        {
            return new ApmConversionDecision(ReportOnly, InterfaceContractReason);
        }

        if (!IsDeclaredInSource(beginMethod) || !IsDeclaredInSource(pair.EndMethod))
        {
            return new ApmConversionDecision(ReportOnly, ExternalTypeReason);
        }

        if (!SymbolEqualityComparer.Default.Equals(
                containingType, pair.EndMethod.ContainingType))
        {
            return new ApmConversionDecision(ReportOnly, SplitPairReason);
        }

        return AugmentDecision;
    }

    private static bool IsDeclaredInSource(IMethodSymbol method)
    {
        return method.Locations.Any(static location => location.IsInSource);
    }
}

