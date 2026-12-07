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
public sealed class OverrideSignatureModifierAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeMethod,
            SymbolKind.Method);
    }

    private void AnalyzeMethod(SymbolAnalysisContext context)
    {
        var method = (IMethodSymbol)context.Symbol;
        if (!method.IsOverride
            || method.OverriddenMethod is not { } overriddenMethod)
        {
            return;
        }

        var syntax = method.DeclaringSyntaxReferences
            .FirstOrDefault()
            ?.GetSyntax(context.CancellationToken);
        if (syntax is not MethodDeclarationSyntax declaration)
        {
            return;
        }

        if (!ChangesSignatureModifiers(method, overriddenMethod))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0058(declaration.Identifier.GetLocation()));
    }

    private static bool ChangesSignatureModifiers(
        IMethodSymbol method,
        IMethodSymbol overriddenMethod)
    {
        var parameters = method.Parameters;
        var overriddenParameters = overriddenMethod.Parameters;
        int comparedCount = Math.Min(parameters.Length, overriddenParameters.Length);

        for (int i = 0; i < comparedCount; i++)
        {
            if (ParameterChanged(parameters[i], overriddenParameters[i]))
            {
                return true;
            }
        }

        return parameters.Length != overriddenParameters.Length;
    }

    private static bool ParameterChanged(
        IParameterSymbol parameter,
        IParameterSymbol overriddenParameter)
    {
        if (IsDeclaredParams(parameter) != overriddenParameter.IsParams)
        {
            return true;
        }

        if (parameter.HasExplicitDefaultValue
            != overriddenParameter.HasExplicitDefaultValue)
        {
            return true;
        }

        if (!parameter.HasExplicitDefaultValue)
        {
            return false;
        }

        return !Equals(
            parameter.ExplicitDefaultValue,
            overriddenParameter.ExplicitDefaultValue);
    }

    private static bool IsDeclaredParams(IParameterSymbol parameter)
    {
        // An override parameter symbol inherits IsParams from the overridden
        // method, so the declared modifier has to be read from syntax.
        foreach (var reference in parameter.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is ParameterSyntax syntax
                && syntax.Modifiers.Any(SyntaxKind.ParamsKeyword))
            {
                return true;
            }
        }

        return false;
    }
}

