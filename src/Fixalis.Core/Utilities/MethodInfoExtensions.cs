// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Reflection;

namespace Fixalis.Core.Utilities;

public static class MethodBaseExtensions
{
    extension(MethodBase method)
    {
        public TResult Invoke<TResult>(object? instance, object?[]? arguments)
        {
            return (TResult)method.Invoke(instance, arguments);
        }
    }
}

