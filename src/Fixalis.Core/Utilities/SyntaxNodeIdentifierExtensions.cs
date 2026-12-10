// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Core.Utilities;

public static class SyntaxNodeIdentifierExtensions
{
    public static SyntaxToken? GetDeclarationIdentifier(this SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => method.Identifier,
            PropertyDeclarationSyntax property => property.Identifier,
            EventDeclarationSyntax @event => @event.Identifier,
            BaseTypeDeclarationSyntax type => type.Identifier,
            _ => null,
        };
    }
}

