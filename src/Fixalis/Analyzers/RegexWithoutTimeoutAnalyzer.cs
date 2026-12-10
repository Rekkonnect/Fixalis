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
        var creation = (IObjectCreationOperation)context.Operation;

        if (creation.Type is null || !IsRegexType(creation.Type))
        {
            return;
        }

        AnalyzePattern(context, creation.Arguments, creation.Syntax);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;

        var method = invocation.TargetMethod;

        if (!method.IsStatic || !s_staticMethods.Contains(method.Name))
        {
            return;
        }

        if (!IsRegexType(method.ContainingType))
        {
            return;
        }

        AnalyzePattern(context, invocation.Arguments, invocation.Syntax);
    }

    private static void AnalyzePattern(
        OperationAnalysisContext context,
        ImmutableArray<IArgumentOperation> arguments,
        SyntaxNode syntax)
    {
        if (HasTimeoutArgument(arguments))
        {
            return;
        }

        var patternArgument = arguments.FirstOrDefault(static argument =>
            argument.Parameter?.Name == "pattern");

        if (patternArgument is null)
        {
            return;
        }

        // A non-constant pattern has unknown complexity. A constant pattern is
        // only worth warning about when it contains a construct that can cause
        // catastrophic backtracking.
        if (patternArgument.Value.ConstantValue is not
            {
                HasValue: true,
                Value: string pattern,
            })
        {
            Report(context, syntax);
            return;
        }

        if (IsPotentiallyCatastrophic(pattern))
        {
            Report(context, syntax);
        }
    }

    private static void Report(OperationAnalysisContext context, SyntaxNode syntax)
    {
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0069(syntax.GetLocation()));
    }

    private static bool IsRegexType(ITypeSymbol type)
    {
        return type.ToDisplayString() == RegexFullName;
    }

    private static bool HasTimeoutArgument(ImmutableArray<IArgumentOperation> arguments)
    {
        return arguments.Any(static argument =>
            argument.Parameter?.Name == "matchTimeout");
    }

    private static bool IsPotentiallyCatastrophic(string pattern)
    {
        if (string.IsNullOrEmpty(pattern))
        {
            return false;
        }

        // Backreferences and unbounded wildcards are the common catastrophic
        // backtracking shapes. Bounded wildcards such as `.{0,100}` are left
        // alone; their length is explicitly capped.
        return Matches(pattern, @"\\[1-9]|\\k<")
            || Matches(pattern, @"\.(?:\*|\+)")
            || Matches(pattern, @"\((?:[^()]|\\.)*[+*](?:[^()]|\\.)*\)[+*]")
            || Matches(pattern, @"\((?:[^()]|\\.)*\|(?:[^()]|\\.)*\)[+*]")
            || Matches(pattern, @"\)\{[0-9]+,\}");
    }

    private static bool Matches(string pattern, string expression)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(
            pattern,
            expression,
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    }
}

