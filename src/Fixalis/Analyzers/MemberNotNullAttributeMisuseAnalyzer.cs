// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>MemberNotNull</c> and <c>MemberNotNullWhen</c> attributes that
/// name unknown members or, for <c>MemberNotNullWhen</c>, are not on a
/// boolean-returning method.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MemberNotNullAttributeMisuseAnalyzer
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
        if (attributeName is not ("MemberNotNullAttribute" or "MemberNotNullWhenAttribute"))
        {
            return;
        }

        if (attributeName is "MemberNotNullWhenAttribute"
            && (symbol is not IMethodSymbol method
                || method.ReturnType.SpecialType != SpecialType.System_Boolean))
        {
            Report(context, attribute);
            return;
        }

        var memberNames = attribute.ConstructorArguments[^1];
        var memberNameArguments = memberNames.Kind == TypedConstantKind.Array
            ? memberNames.Values
            : [memberNames];

        if (memberNameArguments.Length == 0)
        {
            Report(context, attribute);
            return;
        }

        var containingType = symbol.ContainingType;
        foreach (var memberNameArg in memberNameArguments)
        {
            var memberName = (string)memberNameArg.Value!;

            var memberExists = containingType.GetMembers(memberName).Any(member =>
                member.IsStatic == symbol.IsStatic
                && member.Kind is SymbolKind.Field or SymbolKind.Property
                    or SymbolKind.Event or SymbolKind.Method);

            if (!memberExists)
            {
                Report(context, attribute);
                return;
            }
        }
    }

    private static void Report(SymbolAnalysisContext context, AttributeData attribute)
    {
        var location = attribute.ApplicationSyntaxReference!.GetSyntax().GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0087(location));
    }
}

