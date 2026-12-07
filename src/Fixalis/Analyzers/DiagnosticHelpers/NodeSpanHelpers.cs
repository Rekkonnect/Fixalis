// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Analyzers.DiagnosticHelpers;

[ImportedRoseLynnUtility]
public static class NodeSpanHelpers
{
    public static Location GetInvocationOnlyLocation(this SyntaxNode syntax)
    {
        return syntax switch
        {
            InvocationExpressionSyntax invocation
                => GetInvocationNameAndArgumentsListLocation(invocation),

            _ => syntax.GetLocation()!,
        };
    }

    public static Location GetDeclarationSignatureOnlyLocation(
        this SyntaxNode syntax,
        bool includeModifiers)
    {
        return syntax switch
        {
            MethodDeclarationSyntax method
                => GetDeclarationSignatureOnlyLocation(method, includeModifiers),

            PropertyDeclarationSyntax property
                => GetDeclarationSignatureOnlyLocation(property, includeModifiers),

            IndexerDeclarationSyntax indexer
                => GetDeclarationSignatureOnlyLocation(indexer, includeModifiers),

            EventDeclarationSyntax @event
                => GetDeclarationSignatureOnlyLocation(@event, includeModifiers),

            _ => syntax.GetLocation()!,
        };
    }

    private static Location GetInvocationNameAndArgumentsListLocation(
        InvocationExpressionSyntax invocation)
    {
        var name = GetInvokedName(invocation);
        var argumentList = invocation.ArgumentList;
        return LocationHelpers.FromNodeBounds(name, argumentList);
    }

    private static SyntaxNodeOrToken GetInvokedName(
        InvocationExpressionSyntax invocation)
    {
        var expression = invocation.Expression;
        return expression switch
        {
            MemberAccessExpressionSyntax member => member.Name,
            AliasQualifiedNameSyntax alias => alias.Name,
            MemberBindingExpressionSyntax binding => binding.Name,
            _ => expression,
        };
    }

    private static Location GetDeclarationSignatureOnlyLocation(
        MethodDeclarationSyntax method,
        bool includeModifiers)
    {
        return GetDeclarationSignatureOnlyLocation(
            method.Modifiers,
            method.ReturnType,
            method.ParameterList,
            includeModifiers);
    }

    private static Location GetDeclarationSignatureOnlyLocation(
        PropertyDeclarationSyntax property,
        bool includeModifiers)
    {
        return GetDeclarationSignatureOnlyLocation(
            property.Modifiers,
            property.Type,
            property.Identifier,
            includeModifiers);
    }

    private static Location GetDeclarationSignatureOnlyLocation(
        IndexerDeclarationSyntax indexer,
        bool includeModifiers)
    {
        return GetDeclarationSignatureOnlyLocation(
            indexer.Modifiers,
            indexer.Type,
            indexer.ParameterList,
            includeModifiers);
    }

    private static Location GetDeclarationSignatureOnlyLocation(
        EventDeclarationSyntax @event,
        bool includeModifiers)
    {
        return GetDeclarationSignatureOnlyLocation(
            @event.Modifiers,
            @event.Type,
            @event.Identifier,
            includeModifiers);
    }

    private static Location GetDeclarationSignatureOnlyLocation(
        SyntaxTokenList modifiers,
        SyntaxNodeOrToken alternativeStart,
        SyntaxNodeOrToken endNode,
        bool includeModifiers)
    {
        var modifiersLocation = ConditionallyGetTokenListLocation(
            modifiers, includeModifiers);

        var startLocation = modifiersLocation ?? alternativeStart.GetLocation()!;
        var endLocation = endNode.GetLocation()!;
        return LocationHelpers.FromBounds(startLocation, endLocation);
    }

    private static Location? ConditionallyGetTokenListLocation(
        SyntaxTokenList list,
        bool include)
    {
        return include
            ? GetTokenListLocation(list)
            : null;
    }

    private static Location? GetTokenListLocation(
        SyntaxTokenList list)
    {
        if (list.Count is 0)
        {
            return null;
        }

        var first = list.First();
        var last = list.Last();
        return LocationHelpers.FromNodeBounds(first, last);
    }
}

