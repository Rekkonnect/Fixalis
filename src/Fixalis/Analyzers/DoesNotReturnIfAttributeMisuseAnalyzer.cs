// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>DoesNotReturnIf</c> attributes on parameters that are not
/// <see langword="bool"/>.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DoesNotReturnIfAttributeMisuseAnalyzer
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
                    != "System.Diagnostics.CodeAnalysis"
                || attributeClass.Name != "DoesNotReturnIfAttribute")
            {
                continue;
            }

            if (parameter.Type.SpecialType != SpecialType.System_Boolean)
            {
                Report(context, attribute);
            }
        }
    }

    private static void Report(SymbolAnalysisContext context, AttributeData attribute)
    {
        var location = GetAttributeNameLocation(attribute);
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0088(location));
    }

    private static Location GetAttributeNameLocation(AttributeData attribute)
    {
        return attribute.ApplicationSyntaxReference?.GetSyntax() is AttributeSyntax attributeSyntax
            ? attributeSyntax.Name.GetLocation()
            : attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                ?? Location.None;
    }
}

