// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities;

public static class ListValuedDictionaryExtensions
{
    extension<TKey, TCollection, TValue>(IDictionary<TKey, TCollection> dictionary)
        where TCollection : IList<TValue>, new()
    {
        public void Add(TKey key, TValue value)
        {
            if (!dictionary.TryGetValue(key, out var list))
            {
                list = [];
            }
            list.Add(value);
        }

        public void RemoveClearList(TKey key, TValue value)
        {
            if (dictionary.TryGetValue(key, out var list))
            {
                list.Remove(value);
                if (list.Count == 0)
                {
                    dictionary.Remove(key);
                }
            }
        }
    }
}

