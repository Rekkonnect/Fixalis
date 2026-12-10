// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

public static class QualifiedSymbolNameMatchExtensions
{
    public static bool MatchesThisOrAnyBase(
        this QualifiedSymbolNameMatch match,
        ITypeSymbol? named)
    {
        return match.MatchesAny(named?.AllBaseTypesAndSelf());
    }
}

