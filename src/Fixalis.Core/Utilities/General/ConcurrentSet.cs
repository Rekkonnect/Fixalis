// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;

namespace Fixalis.Core.Utilities.General;

// The idea of using byte is inspired by dotnet/roslyn
[ImportedGaryonUtility]
public sealed class ConcurrentSet<T> : ConcurrentDictionary<T, byte>
    where T : notnull
{
    // Shadow the Values property because the byte value is irrelevant
    public new ICollection<T> Values => Keys;

    public void Add(T value)
    {
        AddOrUpdate(value, (byte)default, UpdateValueFactory);
    }

    public bool TryRemove(T value)
    {
        return TryRemove(value, out _);
    }

    private static byte UpdateValueFactory(T key, byte value)
    {
        return default;
    }
}

