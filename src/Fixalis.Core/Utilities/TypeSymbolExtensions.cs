// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public static class TypeSymbolExtensions
{
    extension(ITypeSymbol type)
    {
        public int Arity => type is INamedTypeSymbol named
            ? named.Arity : 0;
    }
}

