// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public static class SyntaxTriviaExtensions
{
    public static SyntaxTriviaList Prepend(this SyntaxTriviaList trivia, SyntaxTriviaList @new)
    {
        if (@new is [])
        {
            return trivia;
        }

        return trivia.InsertRange(0, @new);
    }
}

