// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Core.Utilities;

public static class BinaryExpressionExtensions
{
    public static bool SpansInLeftSideOfParent(this ExpressionSyntax expression)
    {
        return expression.Parent.LeftSideOfExpression()
            ?.Span.Contains(expression.Span)
            ?? false;
    }

    public static SyntaxNode? LeftSideOfExpression(this SyntaxNode? expression)
    {
        return expression switch
        {
            ConditionalAccessExpressionSyntax conditional
                => conditional.Expression,

            QualifiedNameSyntax qualified
                => qualified.Left,

            AliasQualifiedNameSyntax qualified
                => qualified.Alias,

            MemberAccessExpressionSyntax access
                => access.Expression,

            ElementAccessExpressionSyntax access
                => access.Expression,

            AssignmentExpressionSyntax assignment
                => assignment.Left,

            BinaryExpressionSyntax binary
                => binary.Left,

            IsPatternExpressionSyntax isPattern
                => isPattern.Expression,

            BinaryPatternSyntax binaryPattern
                => binaryPattern.Left,

            SubpatternSyntax subpattern
                => subpattern.ExpressionColon?.Expression,

            _ => null,
        };
    }
}

