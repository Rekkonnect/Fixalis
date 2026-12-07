// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeRefactorings;

namespace Fixalis.Utilities;

[ImportedRoseLynnUtility]
public static class CodeRefactoringContextExtensions
{
    extension(CodeRefactoringContext context)
    {
        public async Task<SyntaxNode?> GetSyntaxNodeAsync()
        {
            return await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        }

        public Solution Solution => context.Document.Solution;
    }
}

