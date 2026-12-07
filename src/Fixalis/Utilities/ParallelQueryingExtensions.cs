// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Extensions;
using System.Collections.Concurrent;
using System.Threading.Tasks.Dataflow;

namespace Fixalis.Utilities;

public static class ParallelQueryingExtensions
{
    public static async Task<IReadOnlyCollection<TResult>> ParallellyCompute<TResult>(
        this IEnumerable<Task<TResult>> tasks,
        CancellationToken cancellationToken)
    {
        var taskList = tasks.ToReadOnlyListOrExisting();

        if (taskList.Count is 0)
        {
            return [];
        }

        var results = new ConcurrentBag<TResult>();
        var block = new ActionBlock<Task<TResult>>(
            AddResult,
            new ExecutionDataflowBlockOptions
            {
                BoundedCapacity = taskList.Count,
                CancellationToken = cancellationToken,
            });

        foreach (var task in taskList)
        {
            await block.SendAsync(task);
        }

        block.Complete();

        await block.Completion;

        return results;

        async Task AddResult(Task<TResult> task)
        {
            var result = await task;
            results.Add(result);
        }
    }
}

