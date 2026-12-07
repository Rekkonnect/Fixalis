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
public sealed class IFormatProviderMissingAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private static readonly HashSet<string> s_parsedMethods =
    [
        "Parse",
        "ParseExact",
        "TryParse",
        "TryParseExact",
    ];

    private static readonly HashSet<SpecialType> s_cultureSensitiveSpecialTypes =
    [
        SpecialType.System_Int16,
        SpecialType.System_Int32,
        SpecialType.System_Int64,
        SpecialType.System_UInt16,
        SpecialType.System_UInt32,
        SpecialType.System_UInt64,
        SpecialType.System_Byte,
        SpecialType.System_SByte,
        SpecialType.System_Single,
        SpecialType.System_Double,
        SpecialType.System_Decimal,
        SpecialType.System_IntPtr,
        SpecialType.System_UIntPtr,
    ];

    private static readonly HashSet<string> s_cultureSensitiveTypeNames =
    [
        nameof(DateTime),
        nameof(DateTimeOffset),
        nameof(TimeSpan),
        "DateOnly",
        "TimeOnly",
    ];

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
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (!IsFormatProviderSensitive(method))
        {
            return;
        }

        if (HasFormatProviderArgument(invocation))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0067(location));
    }

    private static bool IsFormatProviderSensitive(IMethodSymbol method)
    {
        if (method.IsStatic && method.ContainingType is { Name: nameof(String) }
            && method.Name == nameof(string.Format))
        {
            return true;
        }

        if (method.IsStatic && s_parsedMethods.Contains(method.Name))
        {
            return IsCultureSensitiveType(method.ContainingType);
        }

        if (!method.IsStatic && method.Name == nameof(IFormattable.ToString))
        {
            return IsCultureSensitiveType(method.ContainingType);
        }

        return false;
    }

    private static bool IsCultureSensitiveType(INamedTypeSymbol? containingType)
    {
        if (containingType is null)
        {
            return false;
        }

        if (s_cultureSensitiveSpecialTypes.Contains(containingType.SpecialType))
        {
            return true;
        }

        return s_cultureSensitiveTypeNames.Contains(containingType.Name)
            && containingType.ContainingNamespace.HasQualifiedName("System");
    }

    private static bool HasFormatProviderArgument(IInvocationOperation invocation)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (IsFormatProviderSymbol(argument.Parameter?.Type))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsFormatProviderSymbol(ITypeSymbol? type)
    {
        if (type is null)
        {
            return false;
        }

        var definition = type.OriginalDefinition;
        return definition is { Name: "IFormatProvider" or "CultureInfo" }
            && definition.ContainingNamespace.HasQualifiedName("System");
    }
}

