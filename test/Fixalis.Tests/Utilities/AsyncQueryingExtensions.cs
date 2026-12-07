// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Tests.Utilities;

public static class AsyncQueryingExtensions
{
    public static async IAsyncEnumerable<TResult> EnumerateEachResults<TResult>(
        this IEnumerable<Task<TResult>> tasks)
    {
        await foreach (var task in Task.WhenEach(tasks))
        {
            yield return task.Result;
        }
    }
}

