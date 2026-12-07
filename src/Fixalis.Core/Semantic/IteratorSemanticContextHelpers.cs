// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Semantic;

[RoseLynnUtility]
public static class IteratorSemanticContextHelpers
{
    public static bool IsInIteratorContext(this SyntaxNode node)
    {
        var containingDeclaration = node.GetContainingDeclaration();
        if (containingDeclaration is null)
        {
            return false;
        }

        return containingDeclaration.HasYieldStatements();
    }
}

