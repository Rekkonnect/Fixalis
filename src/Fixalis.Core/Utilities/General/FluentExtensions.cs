// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using System.Collections.Concurrent;
using System.Collections.Immutable;

namespace Fixalis.Core.Utilities.General;

public static class FluentExtensions
{
    public static TResult? SelectOrNull<TSource, TResult>(
        this TSource? source,
        Func<TSource, TResult> selector)
        where TSource : class
        where TResult : class
    {
        if (source is null)
        {
            return null;
        }

        return selector(source);
    }

    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source)
        where T : class
    {
        return source.Where(static s => s is not null)!;
    }

    public static void RunNonNull<T>(this T? source, Action<T> action)
    {
        if (source is not null)
        {
            action(source);
        }
    }

    public static void Clear<T>(this ConcurrentBag<T> bag)
    {
        while (bag.TryTake(out _))
        {
        }
    }

    public static async Task<T> Await<T>(this Task<T> task)
    {
        return await task;
    }

    public static async Task<T?> AwaitNullable<T>(this Task<T>? task)
        where T : class
    {
        if (task is not null)
        {
            return await task;
        }

        return default;
    }

    public static async Task<T?> AwaitNullableStruct<T>(this Task<T>? task)
        where T : struct
    {
        if (task is not null)
        {
            return await task;
        }

        return default;
    }

    public static T? AsStruct<T>(this object source)
        where T : struct
    {
        if (source is T s)
        {
            return s;
        }

        return null;
    }

    [ImportedRoseLynnUtility]
    [GaryonUtility]
    public static bool IsSingle<T>(this IEnumerable<T> source, out T? single)
    {
        single = default;
        using var enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            return false;
        }

        var current = enumerator.Current;

        if (enumerator.MoveNext())
        {
            return false;
        }

        single = current;
        return true;
    }

    public static EquatableImmutableArray<T> ToEquatableImmutableArray<T>(
        this IEnumerable<T> source)
    {
        return source
            .ToImmutableArray()
            .ToEquatableImmutableArray();
    }

    public static EquatableImmutableArray<T> ToEquatableImmutableArray<T>(
        this ImmutableArray<T> source)
    {
        return new(source);
    }

    public static Dictionary<TNewKey, TValue> TransformKeys<TKey, TValue, TNewKey>(
        this IReadOnlyDictionary<TKey, TValue> source,
        Func<TKey, TNewKey> keySelector)
    {
        var result = new Dictionary<TNewKey, TValue>(source.Count);

        foreach (var kvp in source)
        {
            var newKey = keySelector(kvp.Key);
            result[newKey] = kvp.Value;
        }

        return result;
    }

    public static Dictionary<TKey, TNewValue> TransformValues<TKey, TValue, TNewValue>(
        this IReadOnlyDictionary<TKey, TValue> source,
        Func<TValue, TNewValue> valueSelector)
    {
        var result = new Dictionary<TKey, TNewValue>(source.Count);

        foreach (var kvp in source)
        {
            var newValue = valueSelector(kvp.Value);
            result[kvp.Key] = newValue;
        }

        return result;
    }

    public static void Deconstruct<TKey, TValue>(
        this KeyValuePair<TKey, TValue> kvp,
        out TKey key,
        out TValue value)
    {
        key = kvp.Key;
        value = kvp.Value;
    }

    public static bool IsAny<T>(this T source, params IReadOnlyList<Predicate<T>> predicates)
    {
        return predicates.Any(p => p(source));
    }

    public static IEnumerable<IGrouping<TKey, TValue>> WhereNotNullKeys<TKey, TValue>(
        this IEnumerable<IGrouping<TKey?, TValue>> grouping)
    {
        return grouping
            .Where(s => s.Key is not null)!
            .AsEnumerable<IGrouping<TKey, TValue>>()
            ;
    }

    public static IEnumerable<(TA First, TB Second)> Zip<TA, TB>(
        this IEnumerable<TA> source,
        IEnumerable<TB> other)
    {
        return source.Zip(other, static (a, b) => (a, b));
    }

    public static Dictionary<TKey, List<TValue>> ToDictionary<TKey, TValue>(
        this IEnumerable<IGrouping<TKey, TValue>> groupings)
    {
        return groupings.ToDictionary(s => s.Key, s => s.ToList());
    }

    public static IEnumerable<TSource> OfAnyType<TSource, TA, TB>(this IEnumerable<TSource> source)
        where TA : TSource
        where TB : TSource
    {
        return source.Where(t => t is TA or TB);
    }

    public static IEnumerable<TSource> OfAnyType<TSource, TA, TB, TC>(this IEnumerable<TSource> source)
        where TA : TSource
        where TB : TSource
        where TC : TSource
    {
        return source.Where(t => t is TA or TB or TC);
    }

    public static IEnumerable<TSource> OfAnyType<TSource, TA, TB, TC, TD>(this IEnumerable<TSource> source)
        where TA : TSource
        where TB : TSource
        where TC : TSource
        where TD : TSource
    {
        return source.Where(t => t is TA or TB or TC or TD);
    }
}

