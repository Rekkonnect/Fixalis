// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Core.Semantic;

[RoseLynnUtility]
public static class StaticInitializationHelpers
{
    public static bool IsInStaticInitializationContext(SyntaxNode node)
    {
        foreach (var currentNode in node.AncestorsAndSelf())
        {
            switch (currentNode)
            {
                case LocalFunctionStatementSyntax:
                case AnonymousFunctionExpressionSyntax:
                    return false;
            }

            if (currentNode is FieldDeclarationSyntax field)
            {
                return field.Modifiers.HasKind(SyntaxKind.StaticKeyword);
            }

            if (currentNode is ConstructorDeclarationSyntax ctor)
            {
                return ctor.Modifiers.HasKind(SyntaxKind.StaticKeyword);
            }
        }

        return false;
    }
}

