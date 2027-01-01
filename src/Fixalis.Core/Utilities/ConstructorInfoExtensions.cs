// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Reflection;

namespace Fixalis.Core.Utilities;

[ImportedGaryonUtility]
public static class ConstructorInfoExtensions
{
    extension(ConstructorInfo constructor)
    {
        public TResult Invoke<TResult>(object?[]? arguments)
        {
            return (TResult)constructor.Invoke(arguments);
        }
    }
}

