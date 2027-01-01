// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>MemberNotNull</c> and <c>MemberNotNullWhen</c> attributes that
/// name unknown members, list no member names, or, for
/// <c>MemberNotNullWhen</c>, are not on a boolean-returning method. Each
/// diagnostic marks the exact source that is wrong: the offending member-name
/// argument, the attribute name for an empty list, or the method identifier.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MemberNotNullAttributeMisuseAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string MemberNotNullAttributeName = "MemberNotNullAttribute";
    private const string MemberNotNullWhenAttributeName = "MemberNotNullWhenAttribute";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeSymbol,
            SymbolKind.Method,
            SymbolKind.Property);
    }

    private void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        var symbol = context.Symbol;

        foreach (var attribute in symbol.GetAttributes())
        {
            AnalyzeAttribute(context, symbol, attribute);
        }
    }

    private void AnalyzeAttribute(
        SymbolAnalysisContext context,
        ISymbol symbol,
        AttributeData attribute)
    {
        var attributeClass = attribute.AttributeClass!;
        if (attributeClass.ContainingNamespace.ToDisplayString()
            != "System.Diagnostics.CodeAnalysis")
        {
            return;
        }

        var attributeName = attributeClass.Name;
        if (attributeName is not (MemberNotNullAttributeName or MemberNotNullWhenAttributeName))
        {
            return;
        }

        var isMemberNotNullWhen = attributeName == MemberNotNullWhenAttributeName;
        var attributeDisplayName = isMemberNotNullWhen ? "MemberNotNullWhen" : "MemberNotNull";

        if (isMemberNotNullWhen
            && (symbol is not IMethodSymbol method
                || method.ReturnType.SpecialType != SpecialType.System_Boolean))
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0109(
                    GetMethodIdentifierLocation(symbol, attribute),
                    attributeDisplayName,
                    symbol.Name));
            return;
        }

        if (attribute.ConstructorArguments.IsDefaultOrEmpty)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0110(
                    GetAttributeNameLocation(attribute),
                    attributeDisplayName));
            return;
        }

        var memberNames = attribute.ConstructorArguments[^1];
        if (memberNames.Kind == TypedConstantKind.Error
            || (memberNames.Kind == TypedConstantKind.Array
                && memberNames.Values.IsDefaultOrEmpty))
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0110(
                    GetAttributeNameLocation(attribute),
                    attributeDisplayName));
            return;
        }

        var memberNameArguments = memberNames.Kind == TypedConstantKind.Array
            ? memberNames.Values
            : [memberNames];

        var memberNameLocations = GetMemberNameArgumentLocations(attribute, isMemberNotNullWhen);
        var containingType = symbol.ContainingType;
        for (int i = 0; i < memberNameArguments.Length; i++)
        {
            var memberName = memberNameArguments[i].Value as string ?? string.Empty;

            var memberExists = containingType.GetMembers(memberName).Any(member =>
                member.IsStatic == symbol.IsStatic
                && member.Kind is SymbolKind.Field or SymbolKind.Property
                    or SymbolKind.Event or SymbolKind.Method);

            if (!memberExists)
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0087(
                        GetMemberNameArgumentLocation(
                            memberNameLocations, i, memberNameArguments.Length, attribute),
                        attributeDisplayName,
                        memberName));
            }
        }
    }

    private static List<Location> GetMemberNameArgumentLocations(
        AttributeData attribute,
        bool isMemberNotNullWhen)
    {
        var locations = new List<Location>();
        if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax attributeSyntax
            || attributeSyntax.ArgumentList is null)
        {
            return locations;
        }

        int positionalIndex = 0;
        foreach (var argument in attributeSyntax.ArgumentList.Arguments)
        {
            var parameterName = argument.NameColon?.Name.Identifier.ValueText;
            if (parameterName is null)
            {
                if (isMemberNotNullWhen && positionalIndex == 0)
                {
                    positionalIndex++;
                    continue;
                }

                positionalIndex++;
            }
            else if (isMemberNotNullWhen && parameterName == "returnValue")
            {
                continue;
            }

            AddExpressionLocations(argument.Expression, locations);
        }

        return locations;
    }

    private static void AddExpressionLocations(
        ExpressionSyntax expression,
        List<Location> locations)
    {
        switch (expression)
        {
            case ArrayCreationExpressionSyntax { Initializer: { } initializer }:
                AddInitializerLocations(initializer, locations);
                break;
            case ImplicitArrayCreationExpressionSyntax implicitArray:
                AddInitializerLocations(implicitArray.Initializer, locations);
                break;
            default:
                locations.Add(expression.GetLocation());
                break;
        }
    }

    private static void AddInitializerLocations(
        InitializerExpressionSyntax initializer,
        List<Location> locations)
    {
        foreach (var expression in initializer.Expressions)
        {
            AddExpressionLocations(expression, locations);
        }
    }

    private static Location GetMemberNameArgumentLocation(
        List<Location> memberNameLocations,
        int index,
        int expectedCount,
        AttributeData attribute)
    {
        if (memberNameLocations.Count == expectedCount)
        {
            return memberNameLocations[index];
        }

        return memberNameLocations.Count == 1
            ? memberNameLocations[0]
            : GetAttributeNameLocation(attribute);
    }

    private static Location GetAttributeNameLocation(AttributeData attribute)
    {
        return attribute.ApplicationSyntaxReference?.GetSyntax() is AttributeSyntax attributeSyntax
            ? attributeSyntax.Name.GetLocation()
            : attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                ?? Location.None;
    }

    private static Location GetMethodIdentifierLocation(
        ISymbol symbol,
        AttributeData attribute)
    {
        return symbol.Locations.FirstOrDefault(static location => location.IsInSource)
            ?? GetAttributeNameLocation(attribute);
    }
}

