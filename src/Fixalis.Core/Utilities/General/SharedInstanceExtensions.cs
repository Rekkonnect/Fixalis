// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public static class SharedInstanceExtensions
{
    extension<T>(T)
        where T : class, ISharedInstance, new()
    {
        public static T Shared => Singleton<T>.Shared;
    }

    private sealed class Singleton<T>
        where T : new()
    {
        public static T Shared { get; } = new();
    }
}

