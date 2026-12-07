// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Fixalis.Utilities;

[ImportedRoseLynnUtility]
public static class CodeFixContextExtensions
{
    extension(CodeFixContext context)
    {
        public Solution Solution => context.Document.Solution;
    }
}

