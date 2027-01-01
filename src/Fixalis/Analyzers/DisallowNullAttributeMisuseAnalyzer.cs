// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers.DiagnosticHelpers;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>DisallowNull</c> attributes that forbid null where the type already does.
/// <para>
/// The rule covers shapes that are provably a no-op without flow analysis: a
/// non-nullable value type, an explicitly non-nullable reference type that already
/// rejects null, and an <c>out</c> parameter that has no input value to constrain.
/// Bodies are not analysed.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DisallowNullAttributeMisuseAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string AttributeName = "DisallowNullAttribute";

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
                    DiagnosticsFactory.CreateFXL0094(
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
            || NullabilityAnnotationHelpers.IsNonNullableReferenceType(annotatedType))
        {
            return true;
        }

        return symbol is IParameterSymbol parameter
            && NullabilityAnnotationHelpers.IsOutputOnlyRefKind(parameter.RefKind);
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

