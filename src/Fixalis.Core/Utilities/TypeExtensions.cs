// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities;

public static class TypeExtensions
{
    extension(Type type)
    {
        public bool IsAssignableTo(Type other)
        {
            return other.IsAssignableFrom(type);
        }
    }
}

