// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public sealed record AwaitableTypeInfo(
    INamedTypeSymbol Type,
    AwaiterTypeInfo AwaiterTypeInfo)
{
    public ITypeSymbol AwaiterType => AwaiterTypeInfo.Type;
    public ITypeSymbol ResultType => AwaiterTypeInfo.ResultType;
}

[ImportedRoseLynnUtility]
public sealed record AwaiterTypeInfo(
    INamedTypeSymbol Type,
    ITypeSymbol ResultType,
    IPropertySymbol IsCompletedProperty,
    IMethodSymbol GetResultMethod,
    IMethodSymbol? OnCompletedMethod,
    IMethodSymbol? UnsafeOnCompletedMethod);

