// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public static class ComparisonExtensions
{
    /// <summary>
    /// Provides access to an ergonomic declarative approach to comparing by
    /// multiple properties.
    /// </summary>
    public static ComparisonSource<T> BeginCompare<T>(this T left, T right)
    {
        return new(left, right);
    }
}

