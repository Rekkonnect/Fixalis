// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Editing;

namespace Fixalis.Core.Utilities;

public static class SyntaxEditorExtensions
{
    extension(SyntaxEditor syntaxEditor)
    {
        [Obsolete("Causes exceptions down the line; avoid or reimplement", error: true)]
        public void ReplaceRoot(SyntaxNode newRoot)
        {
            syntaxEditor.ReplaceNode(syntaxEditor.OriginalRoot, newRoot);
        }
    }
}

