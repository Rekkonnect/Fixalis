// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public readonly record struct EquatableImmutableArray<T>(ImmutableArray<T> Array)
    : IEquatable<EquatableImmutableArray<T>>
{
    public int CompareTo(EquatableImmutableArray<T> other)
    {
        return Array.BeginCompare(other.Array)
            .By(s => s.Length)
            .ThenBy(s => s.GetHashCode())
            .Result
            ;
    }

    public int CompareTo(object obj)
    {
        if (obj is EquatableImmutableArray<T> other)
        {
            return CompareTo(other);
        }

        return 1;
    }

    public bool Equals(EquatableImmutableArray<T> other)
    {
        return Array.SequenceEqual(other.Array);
    }

    public override int GetHashCode()
    {
        const int startCode = unchecked((int)0x9876F120);
        const int nullCode = unchecked((int)0x9021B8A4);

        int result = startCode;
        foreach (var element in Array)
        {
            result ^= element?.GetHashCode() ?? nullCode;
        }
        return result;
    }
}

