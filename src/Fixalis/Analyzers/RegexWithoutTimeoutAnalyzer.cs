// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class RegexWithoutTimeoutAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string RegexFullName = "System.Text.RegularExpressions.Regex";

    private static readonly HashSet<string> s_staticMethods =
    [
        nameof(System.Text.RegularExpressions.Regex.IsMatch),
        nameof(System.Text.RegularExpressions.Regex.Match),
        nameof(System.Text.RegularExpressions.Regex.Matches),
        nameof(System.Text.RegularExpressions.Regex.Replace),
        nameof(System.Text.RegularExpressions.Regex.Split),
    ];

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeObjectCreation,
            OperationKind.ObjectCreation);
        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
    }

    private void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        if (context.Operation is not IObjectCreationOperation creation)
        {
            return;
        }

        if (creation.Type is null || !IsRegexType(creation.Type))
        {
            return;
        }

        if (HasTimeoutArgument(creation.Arguments))
        {
            return;
        }

        var location = creation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0069(location));
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (method is null)
        {
            return;
        }

        if (!method.IsStatic || !s_staticMethods.Contains(method.Name))
        {
            return;
        }

        if (!IsRegexType(method.ContainingType))
        {
            return;
        }

        if (HasTimeoutArgument(invocation.Arguments))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0069(location));
    }

    private static bool IsRegexType(ITypeSymbol type)
    {
        return type.ToDisplayString() == RegexFullName;
    }

    private static bool HasTimeoutArgument(ImmutableArray<IArgumentOperation> arguments)
    {
        foreach (var argument in arguments)
        {
            var parameter = argument.Parameter;
            if (parameter?.Name == "matchTimeout")
            {
                return true;
            }
        }

        return false;
    }
}

