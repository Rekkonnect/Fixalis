// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

public static class RoslynExtensions
{
    public static T? TryGetAt<T>(this SeparatedSyntaxList<T> list, int index)
        where T : SyntaxNode
    {
        if (list.Count <= index)
        {
            return null;
        }

        return list[index];
    }
}

