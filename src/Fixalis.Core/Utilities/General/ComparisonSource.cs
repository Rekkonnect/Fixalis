// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public readonly record struct ComparisonSource<T>(T Left, T Right)
{
    public ComparisonInfo<T> Self()
    {
        int comparison;
        if (Left is IComparable<T> leftComparable)
        {
            comparison = leftComparable.CompareTo(Right);
        }
        else
        {
            comparison = Comparer<T>.Default.Compare(Left, Right);
        }
        return new(this, comparison);
    }

    public ComparisonInfo<T> By<TResult>(Func<T, TResult> selector)
        where TResult : IComparable<TResult>
    {
        var left = selector(Left);
        var right = selector(Right);
        var comparison = left.CompareTo(right);
        return new(this, comparison);
    }
}

