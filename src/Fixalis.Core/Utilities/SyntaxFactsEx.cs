// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

public static class SyntaxFactsEx
{
    public static string? GetArgumentName<T>(T argumentSyntax)
        where T : SyntaxNode
    {
        return argumentSyntax switch
        {
            Microsoft.CodeAnalysis.CSharp.Syntax.ArgumentSyntax csArgument
                => csArgument.NameColon?.Name?.Identifier.Text,

            Microsoft.CodeAnalysis.CSharp.Syntax.AttributeArgumentSyntax csArgument
                => csArgument.NameColon?.Name?.Identifier.Text,

            Microsoft.CodeAnalysis.VisualBasic.Syntax.SimpleArgumentSyntax vbArgument
                => vbArgument.NameColonEquals?.Name?.Identifier.Text,

            _ => null,
        };
    }
}

