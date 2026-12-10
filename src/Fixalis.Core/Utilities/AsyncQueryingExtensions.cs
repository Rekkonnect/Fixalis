// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities;

public static class AsyncQueryingExtensions
{
    public static async IAsyncEnumerable<T> WhereAsync<T>(
        this IEnumerable<T> source,
        Func<T, ValueTask<bool>> filter)
    {
        foreach (var value in source)
        {
            var passes = await filter(value);
            if (passes)
            {
                yield return value;
            }
        }
    }

    public static async IAsyncEnumerable<T> WhereAsync<T>(
        this IEnumerable<T> source,
        Func<T, Task<bool>> filter)
    {
        foreach (var value in source)
        {
            var passes = await filter(value);
            if (passes)
            {
                yield return value;
            }
        }
    }

    public static async Task<T?> FirstOrDefaultAsync<T>(
        this IEnumerable<T> source,
        Func<T, ValueTask<bool>> filter)
    {
        foreach (var value in source)
        {
            var passes = await filter(value);
            if (passes)
            {
                return value;
            }
        }
        return default;
    }

    public static async Task<List<T>> ToListAsync<T>(
        this IAsyncEnumerable<T> source,
        CancellationToken cancellationToken = default)
    {
        var list = new List<T>();
        await foreach (var value in source.WithCancellation(cancellationToken))
        {
            list.Add(value);
        }
        return list;
    }

    public static async Task<List<T>> ToListAsync<T>(
        this IEnumerable<Task<T>> source,
        CancellationToken cancellationToken = default)
    {
        var list = new List<T>();
        foreach (var task in source)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var value = await task;
            list.Add(value);
        }
        return list;
    }
}

