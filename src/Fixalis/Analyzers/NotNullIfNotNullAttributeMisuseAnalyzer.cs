// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>NotNullIfNotNull</c> attributes that name a parameter that does
/// not exist. The diagnostic marks the name argument, not the whole attribute.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class NotNullIfNotNullAttributeMisuseAnalyzer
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

        foreach (var parameter in method.Parameters)
        {
            foreach (var attribute in parameter.GetAttributes())
            {
                AnalyzeAttribute(context, method, attribute);
            }
        }

        foreach (var attribute in method.GetReturnTypeAttributes())
        {
            AnalyzeAttribute(context, method, attribute);
        }
    }

    private void AnalyzeAttribute(
        SymbolAnalysisContext context,
        IMethodSymbol method,
        AttributeData attribute)
    {
        var attributeClass = attribute.AttributeClass;
        if (attributeClass is null
            || attributeClass.ContainingNamespace.ToDisplayString()
                != "System.Diagnostics.CodeAnalysis"
            || attributeClass.Name != "NotNullIfNotNullAttribute")
        {
            return;
        }

        if (attribute.ConstructorArguments.Length == 0)
        {
            return;
        }

        var paramName = attribute.ConstructorArguments[0].Value as string;
        if (string.IsNullOrEmpty(paramName))
        {
            return;
        }

        if (!method.Parameters.Any(parameter => parameter.Name == paramName))
        {
            Report(context, attribute);
        }
    }

    private static void Report(SymbolAnalysisContext context, AttributeData attribute)
    {
        var location = GetParameterNameArgumentLocation(attribute)
            ?? attribute.ApplicationSyntaxReference!.GetSyntax().GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0086(location));
    }

    private static Location? GetParameterNameArgumentLocation(AttributeData attribute)
    {
        if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax attributeSyntax)
        {
            return null;
        }

        var argument = attributeSyntax.ArgumentList?.Arguments
            .FirstOrDefault(static argument =>
                argument.NameEquals is null
                && (argument.NameColon is null
                    || argument.NameColon.Name.Identifier.ValueText == "parameterName"));

        return argument?.Expression.GetLocation();
    }
}

