// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers.DiagnosticHelpers;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>MaybeNull</c> attributes that relax a state that is already relaxed.
/// <para>
/// The rule covers shapes that are provably a no-op without flow analysis: a
/// non-nullable value type, a type that already allows null, and a by-value or
/// <c>in</c> parameter whose post-call state the caller never observes. Bodies are
/// not analysed, so a member that provably never returns null is not reported.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MaybeNullAttributeMisuseAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string AttributeName = "MaybeNullAttribute";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeSymbol,
            SymbolKind.Field,
            SymbolKind.Property,
            SymbolKind.Parameter,
            SymbolKind.Method);
    }

    private void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        var symbol = context.Symbol;

        foreach (var attribute in GetAnnotatedAttributes(symbol))
        {
            if (!NullabilityAnnotationHelpers.HasAttributeName(attribute, AttributeName))
            {
                continue;
            }

            if (IsMisuse(symbol))
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0092(
                        NullabilityAnnotationHelpers.GetAttributeLocation(attribute)));
            }
        }
    }

    private static IEnumerable<AttributeData> GetAnnotatedAttributes(ISymbol symbol)
    {
        // These attributes force the `return:` target on methods, so the return
        // value of a method is annotated through GetReturnTypeAttributes.
        if (symbol is IMethodSymbol method)
        {
            return method.GetReturnTypeAttributes();
        }

        return symbol.GetAttributes();
    }

    private static bool IsMisuse(ISymbol symbol)
    {
        var annotatedType = GetAnnotatedType(symbol);
        if (annotatedType is null)
        {
            return false;
        }

        // Nullable-oblivious reference types still gain information from the
        // attribute, so nothing is reported there.
        if (NullabilityAnnotationHelpers.IsObliviousReferenceType(annotatedType))
        {
            return false;
        }

        if (NullabilityAnnotationHelpers.IsNonNullableValueType(annotatedType)
            || NullabilityAnnotationHelpers.IsNullableAnnotatedType(annotatedType))
        {
            return true;
        }

        return symbol is IParameterSymbol parameter
            && NullabilityAnnotationHelpers.IsInputOnlyRefKind(parameter.RefKind);
    }

    private static ITypeSymbol? GetAnnotatedType(ISymbol symbol) => symbol switch
    {
        IParameterSymbol parameter => parameter.Type,
        IFieldSymbol field => field.Type,
        IPropertySymbol property => property.Type,
        IMethodSymbol method => method.ReturnType,
        _ => null,
    };
}

