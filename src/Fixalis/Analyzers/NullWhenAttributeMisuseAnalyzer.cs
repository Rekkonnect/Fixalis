// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>NotNullWhen</c> and <c>MaybeNullWhen</c> attributes on parameters
/// of methods that do not return <see langword="bool"/>.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class NullWhenAttributeMisuseAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeParameter,
            SymbolKind.Parameter);
    }

    private void AnalyzeParameter(SymbolAnalysisContext context)
    {
        var parameter = (IParameterSymbol)context.Symbol;

        foreach (var attribute in parameter.GetAttributes())
        {
            var attributeClass = attribute.AttributeClass;
            if (attributeClass is null
                || attributeClass.ContainingNamespace.ToDisplayString()
                    != "System.Diagnostics.CodeAnalysis")
            {
                continue;
            }

            if (attributeClass.Name is not ("NotNullWhenAttribute" or "MaybeNullWhenAttribute"))
            {
                continue;
            }

            var method = parameter.ContainingSymbol as IMethodSymbol;
            if (method is null
                || method.ReturnsVoid
                || method.ReturnType.SpecialType != SpecialType.System_Boolean)
            {
                Report(context, attribute);
            }
        }
    }

    private static void Report(SymbolAnalysisContext context, AttributeData attribute)
    {
        var location = GetAttributeNameLocation(attribute);
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0017(location, attribute.AttributeClass!.Name));
    }

    private static Location GetAttributeNameLocation(AttributeData attribute)
    {
        return attribute.ApplicationSyntaxReference?.GetSyntax() is AttributeSyntax attributeSyntax
            ? attributeSyntax.Name.GetLocation()
            : attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                ?? Location.None;
    }
}

