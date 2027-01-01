// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Reflection;

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public static class ReflectionExtensions
{
    public static TDelegate CreateDelegate<TDelegate>(this MethodInfo method)
        where TDelegate : Delegate
    {
        return (TDelegate)method.CreateDelegate(typeof(TDelegate));
    }
}

