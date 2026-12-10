// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using SystemUnsafe = System.Runtime.CompilerServices.Unsafe;

namespace Fixalis.Core.Utilities.Unsafe;

public static class UnsafeExtensions
{
    public static TResult UnsafeAs<TResult>(this object? @object)
        where TResult : class
    {
        return SystemUnsafe.As<TResult>(@object);
    }
}

