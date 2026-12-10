// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;
using TUnit.Assertions.Conditions;
using TUnit.Assertions.Core;
using TUnit.Assertions.Enums;

namespace Fixalis.Tests.Assertions;

public static class AssertionExtensions
{
    public static IsEquivalentToAssertion<TCollection, TItem> SequenceEquals<TCollection, TItem>(
        this IAssertionSource<TCollection> assertionSource,
        IEnumerable<TItem> expected,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null)
        where TCollection : IEnumerable<TItem>
    {
#pragma warning disable TUnitAssertions0003 // Manual CallerArgumentExpression parameter provided
        return assertionSource.IsEquivalentTo(expected, CollectionOrdering.Matching, expectedExpression);
#pragma warning restore TUnitAssertions0003 // Manual CallerArgumentExpression parameter provided
    }

    public static NotEquivalentToAssertion<TCollection, TItem> NotSequenceEquals<TCollection, TItem>(
        this IAssertionSource<TCollection> assertionSource,
        IEnumerable<TItem> expected,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null)
        where TCollection : IEnumerable<TItem>
    {
#pragma warning disable TUnitAssertions0003 // Manual CallerArgumentExpression parameter provided
        return assertionSource.IsNotEquivalentTo(expected, CollectionOrdering.Matching, expectedExpression);
#pragma warning restore TUnitAssertions0003 // Manual CallerArgumentExpression parameter provided
    }
}

