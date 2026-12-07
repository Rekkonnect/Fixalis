// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System;

namespace Fixalis.InternalGenerators.Core;

[Flags]
public enum CommonTypeUnionMembersFilters
{
    None,

    /// <summary>
    /// Includes all fully common members, that are all present across all types
    /// in the union. All the common members' signatures must fully match,
    /// including accessor accessibilities, return types and arguments.
    /// </summary>
    FullyCommon = 1 << 0,

    /// <summary>
    /// Includes all partially common members, that are present across at least
    /// two types of all the types in the union.
    /// </summary>
    PartiallyCommon = 1 << 1,

    /// <summary>
    /// Includes all unique members, that are only present in one of the types
    /// in the union.
    /// </summary>
    Unique = 1 << 2,
}

