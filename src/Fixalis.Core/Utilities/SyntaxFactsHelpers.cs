// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis.CSharp;

namespace Fixalis.Core.Utilities;

public static class SyntaxFactsHelpers
{
    public static string ValidIdentifierOrDefault(string identifier, string @default)
    {
        if (SyntaxFacts.IsValidIdentifier(identifier))
        {
            return identifier;
        }

        return @default;
    }
}

