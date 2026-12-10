// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public static class ConfigureAwaitFalseExtensions
{
    extension(Task task)
    {
        public ConfiguredTaskAwaitable NoContext => task.ConfigureAwait(false);
    }

    extension<T>(Task<T> task)
    {
        public ConfiguredTaskAwaitable<T> NoContext => task.ConfigureAwait(false);
    }

    extension(ValueTask task)
    {
        public ConfiguredValueTaskAwaitable NoContext => task.ConfigureAwait(false);
    }

    extension<T>(ValueTask<T> task)
    {
        public ConfiguredValueTaskAwaitable<T> NoContext => task.ConfigureAwait(false);
    }
}

