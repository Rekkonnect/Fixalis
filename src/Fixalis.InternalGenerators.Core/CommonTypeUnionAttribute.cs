// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System;

namespace Fixalis.InternalGenerators.Core;

/*
 * TODO: This needs a massive change in how the attribute customizes behavior
 * Right now, the filters are applied for all common members, including properties,
 * events, methods and indexers. However, it would be of the best interest for
 * consumers to be able to customize the filters applied for each symbol kind,
 * like property setters, events, etc.
 */

/*
 * nameof can specify exactly which member(s) to include/exclude from specific
 * types instead of globally. However this can easily become problematic and
 * offer a worse API experience.
 * Therefore avoiding extra functionality out of nameof is the best bet here.
 * It might be offered through other means like other arguments/properties in
 * the attribute.
 */

/// <summary>
/// Triggers the generation of fields to compose a common type union.
/// </summary>
/// <param name="unionTypes">
/// The types to be included in the union, whose common members will also be
/// generated.
/// </param>
/// <param name="filters">
/// The filters for the common type union members.
/// </param>
/// <param name="includedNames">
/// The names of the members to include in the generated members that invoke the
/// underlying field's member. This list overrides the generally-applied
/// filters.
/// </param>
/// <param name="excludedNames">
/// The names of the members to exclude from the generated members that invoke
/// the underlying field's member. This list overrides the generally-applied
/// filters.
/// </param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = false)]
public sealed class CommonTypeUnionAttribute(
    Type[] unionTypes,
    CommonTypeUnionMembersFilters filters,
    string[]? includedNames = null,
    string[]? excludedNames = null)
    : Attribute
{
    public Type[] UnionTypes { get; } = unionTypes;
    public CommonTypeUnionMembersFilters Filters { get; } = filters;
    public string[]? IncludedNames { get; } = includedNames;
    public string[]? ExcludedNames { get; } = excludedNames;
}

