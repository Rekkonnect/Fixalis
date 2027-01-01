// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Analyzers.DiagnosticHelpers;

/// <summary>
/// Provides the predicates shared by the nullability attribute misuse analyzers
/// (FXL0091 - FXL0094). Every predicate stays conservative: shapes that cannot be
/// decided statically are excluded instead of guessed.
/// </summary>
internal static class NullabilityAnnotationHelpers
{
    public const string NullabilityAttributeNamespace = "System.Diagnostics.CodeAnalysis";

    public static bool HasAttributeName(AttributeData attribute, string attributeName)
    {
        var attributeClass = attribute.AttributeClass;
        return attributeClass is not null
            && attributeClass.Name == attributeName
            && attributeClass.ContainingNamespace.ToDisplayString() == NullabilityAttributeNamespace;
    }

    public static bool IsNonNullableValueType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType || !namedType.IsValueType)
        {
            return false;
        }

        return namedType.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T;
    }

    public static bool IsNonNullableReferenceType(ITypeSymbol type)
    {
        return type.IsReferenceType
            && type.NullableAnnotation == NullableAnnotation.NotAnnotated;
    }

    public static bool IsNullableAnnotatedType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol namedType
            && namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return true;
        }

        return type.NullableAnnotation == NullableAnnotation.Annotated;
    }

    /// <summary>
    /// A reference type from a nullable-oblivious context. The attribute still
    /// carries information there, so the analyzers never report it.
    /// </summary>
    public static bool IsObliviousReferenceType(ITypeSymbol type)
    {
        return type.IsReferenceType
            && type.NullableAnnotation == NullableAnnotation.None;
    }

    public static bool IsInputOnlyRefKind(RefKind refKind)
    {
        return refKind is RefKind.None or RefKind.In;
    }

    public static bool IsOutputOnlyRefKind(RefKind refKind)
    {
        return refKind is RefKind.Out;
    }

    public static Location GetAttributeLocation(AttributeData attribute)
    {
        return attribute.ApplicationSyntaxReference!.GetSyntax().GetLocation();
    }
}

