// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public static class LocationExtensions
{
    public static async Task<SyntaxNode?> GetNodeAsync(
        this Location location, CancellationToken cancellationToken)
    {
        var tree = location.SourceTree;
        if (tree is null)
        {
            return null;
        }
        var root = await tree.GetRootAsync(cancellationToken);
        return root?.FindNode(location.SourceSpan);
    }
}

