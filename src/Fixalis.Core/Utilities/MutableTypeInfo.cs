// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

public record struct MutableTypeInfo(
    ITypeSymbol? Type,
    ITypeSymbol? ConvertedType)
{
    public void SetTypeNullability(NullableAnnotation nullableAnnotation)
    {
        Type = Type?.WithNullableAnnotation(nullableAnnotation);
    }

    public void SetConvertedTypeNullability(NullableAnnotation nullableAnnotation)
    {
        ConvertedType = ConvertedType?.WithNullableAnnotation(nullableAnnotation);
    }

    public static MutableTypeInfo FromTypeInfo(TypeInfo typeInfo)
    {
        return new(typeInfo.Type, typeInfo.ConvertedType);
    }

    public static implicit operator MutableTypeInfo(TypeInfo typeInfo) => FromTypeInfo(typeInfo);
}

