// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class NullabilityAttributeMisuseAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeSymbol,
            SymbolKind.Method,
            SymbolKind.Property,
            SymbolKind.Parameter);
    }

    private void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        var symbol = context.Symbol;
        var attributes = symbol.GetAttributes();

        foreach (var attribute in attributes)
        {
            var attributeClass = attribute.AttributeClass;
            if (attributeClass is null)
            {
                continue;
            }

            var attributeName = attributeClass.Name;

            if (attributeName is "NotNullWhenAttribute" or "MaybeNullWhenAttribute")
            {
                AnalyzeWhenAttribute(context, symbol, attribute, attributeName);
            }
            else if (attributeName is "MemberNotNullAttribute" or "MemberNotNullWhenAttribute")
            {
                AnalyzeMemberNotNullAttribute(context, symbol, attribute, attributeName);
            }
            else if (attributeName is "NotNullIfNotNullAttribute")
            {
                AnalyzeNotNullIfNotNullAttribute(context, symbol, attribute);
            }
            else if (attributeName is "DoesNotReturnIfAttribute")
            {
                AnalyzeDoesNotReturnIfAttribute(context, symbol, attribute);
            }
        }
    }

    private void AnalyzeWhenAttribute(
        SymbolAnalysisContext context,
        ISymbol symbol,
        AttributeData attribute,
        string attributeName)
    {
        var method = symbol switch
        {
            IMethodSymbol methodSymbol => methodSymbol,
            IParameterSymbol parameter => parameter.ContainingSymbol as IMethodSymbol,
            _ => null,
        };

        if (method is null)
        {
            ReportIfLocationAvailable(context, attribute, attributeName);
            return;
        }

        if (method.ReturnsVoid)
        {
            ReportIfLocationAvailable(context, attribute, attributeName);
            return;
        }

        if (method.ReturnType.SpecialType != SpecialType.System_Boolean)
        {
            ReportIfLocationAvailable(context, attribute, attributeName);
            return;
        }

        if (attribute.ConstructorArguments.Length < 1)
        {
            return;
        }

        var argument = attribute.ConstructorArguments[0];
        if (argument.Kind != TypedConstantKind.Primitive || argument.Value is not bool)
        {
            ReportIfLocationAvailable(context, attribute, attributeName);
        }
    }

    private void AnalyzeMemberNotNullAttribute(
        SymbolAnalysisContext context,
        ISymbol symbol,
        AttributeData attribute,
        string attributeName)
    {
        if (attributeName is "MemberNotNullWhenAttribute")
        {
            if (symbol is IMethodSymbol method &&
                method.ReturnType.SpecialType != SpecialType.System_Boolean)
            {
                ReportIfLocationAvailable(context, attribute, attributeName);
                return;
            }
        }

        if (attribute.ConstructorArguments.Length < 1)
        {
            return;
        }

        var memberNames = attribute.ConstructorArguments[attribute.ConstructorArguments.Length - 1];
        var memberNameArguments = memberNames.Kind == TypedConstantKind.Array
            ? memberNames.Values
            : [memberNames];

        if (memberNameArguments.Length == 0)
        {
            ReportIfLocationAvailable(context, attribute, attributeName);
            return;
        }

        var containingType = symbol.ContainingType;
        foreach (var memberNameArg in memberNameArguments)
        {
            if (memberNameArg.Value is not string memberName)
            {
                continue;
            }

            var memberExists = containingType.GetMembers(memberName).Any(m =>
                m.IsStatic == symbol.IsStatic &&
                m.Kind is SymbolKind.Field or SymbolKind.Property or SymbolKind.Event or SymbolKind.Method);

            if (!memberExists)
            {
                ReportIfLocationAvailable(context, attribute, attributeName);
                return;
            }
        }
    }

    private void AnalyzeNotNullIfNotNullAttribute(
        SymbolAnalysisContext context,
        ISymbol symbol,
        AttributeData attribute)
    {
        if (symbol is not IMethodSymbol method)
        {
            return;
        }

        if (attribute.ConstructorArguments.Length < 1)
        {
            return;
        }

        var paramName = attribute.ConstructorArguments[0].Value as string;
        if (string.IsNullOrEmpty(paramName))
        {
            return;
        }

        var paramExists = method.Parameters.Any(p => p.Name == paramName);
        if (!paramExists)
        {
            ReportIfLocationAvailable(context, attribute, "NotNullIfNotNull");
        }
    }

    private void AnalyzeDoesNotReturnIfAttribute(
        SymbolAnalysisContext context,
        ISymbol symbol,
        AttributeData attribute)
    {
        if (attribute.ConstructorArguments.Length < 1)
        {
            return;
        }

        var argument = attribute.ConstructorArguments[0];
        if (argument.Kind != TypedConstantKind.Primitive || argument.Value is not bool)
        {
            ReportIfLocationAvailable(context, attribute, "DoesNotReturnIf");
        }
    }

    private static void ReportIfLocationAvailable(
        SymbolAnalysisContext context,
        AttributeData attribute,
        string attributeName)
    {
        var syntaxReference = attribute.ApplicationSyntaxReference;
        if (syntaxReference is null)
        {
            return;
        }

        var location = syntaxReference.GetSyntax().GetLocation();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0017(location, attributeName));
        }
    }
}

