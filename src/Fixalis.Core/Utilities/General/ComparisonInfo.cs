// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public readonly record struct ComparisonInfo<T>(
    ComparisonSource<T> Source, int Result)
{
    public bool AreEqual => Result is 0;
    public bool AreDifferent => Result is not 0;

    public ComparisonInfo<T> ThenBy<TResult>(Func<T, TResult> selector)
        where TResult : IComparable<TResult>
    {
        if (AreDifferent)
        {
            return this;
        }

        return Source.By(selector);
    }
}

