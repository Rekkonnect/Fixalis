// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;

namespace Fixalis.Analyzers.DiagnosticHelpers;

/// <summary>
/// Recovers the statically known overload set of a dynamic invocation. Passing a
/// dynamic argument turns an otherwise static call into an
/// <see cref="IDynamicInvocationOperation"/>, whose argument operations carry no
/// bound <see cref="IArgumentOperation.Parameter"/>, so the parameter type has to
/// be rediscovered from the invocation expression.
/// </summary>
public static class DynamicInvocationArgumentHelpers
{
    /// <summary>
    /// Gets the parameter that the argument at <paramref name="argumentIndex"/>
    /// is passed to, when the invocation resolves to exactly one ordinary
    /// overload whose parameter can be named at the call site. Returns
    /// <see langword="null"/> when the overload set is ambiguous or when the
    /// parameter cannot be described by a cast.
    /// </summary>
    public static IParameterSymbol? ResolveParameter(
        IDynamicInvocationOperation invocation,
        int argumentIndex,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (argumentIndex < 0 || argumentIndex >= invocation.Arguments.Length)
        {
            return null;
        }

        var arityMatches = GetCandidateMethods(invocation, semanticModel, cancellationToken)
            .Where(static method => method.MethodKind is MethodKind.Ordinary)
            .Where(method => method.Parameters.Length == invocation.Arguments.Length)
            .ToImmutableArray();

        // Two or more arity matches leave the decision to the runtime binder, so
        // no single parameter type is provable.
        if (arityMatches.Length is not 1)
        {
            return null;
        }

        var parameter = arityMatches[0].Parameters[argumentIndex];

        if (parameter.IsParams || parameter.IsOptional)
        {
            return null;
        }

        if (parameter.Type.TypeKind is TypeKind.Dynamic
            || parameter.Type.SpecialType is SpecialType.System_Object)
        {
            // A call site cannot see how the callee consumes the value, so the
            // cast would express nothing that the dynamic argument does not.
            return null;
        }

        if (ContainsTypeParameter(parameter.Type))
        {
            // The parameter type cannot be named at the call site, so the cast
            // the caller would have to write does not exist yet.
            return null;
        }

        return parameter;
    }

    /// <summary>
    /// Gets the methods that the compiler can still see behind a dynamic
    /// invocation, preferring the member group of the invocation expression.
    /// </summary>
    public static ImmutableArray<IMethodSymbol> GetCandidateMethods(
        IDynamicInvocationOperation invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (invocation.Syntax is not InvocationExpressionSyntax { Expression: { } expression })
        {
            return [];
        }

        var memberGroup = semanticModel.GetMemberGroup(expression, cancellationToken)
            .OfType<IMethodSymbol>()
            .ToImmutableArray();
        if (!memberGroup.IsEmpty)
        {
            return memberGroup;
        }

        var candidateSymbols = semanticModel.GetSymbolInfo(expression, cancellationToken)
            .CandidateSymbols
            .OfType<IMethodSymbol>()
            .ToImmutableArray();
        if (!candidateSymbols.IsEmpty)
        {
            return candidateSymbols;
        }

        if (invocation.Operation is not IDynamicMemberReferenceOperation member)
        {
            return [];
        }

        return GetMethodsInHierarchy(
            ResolveDeclaringType(expression, member, semanticModel, cancellationToken),
            member.MemberName);
    }

    private static ITypeSymbol? ResolveDeclaringType(
        ExpressionSyntax expression,
        IDynamicMemberReferenceOperation member,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (expression is MemberAccessExpressionSyntax memberAccess)
        {
            var instanceType = semanticModel.GetTypeInfo(
                memberAccess.Expression,
                cancellationToken).Type;
            if (instanceType is not null && instanceType.TypeKind is not TypeKind.Dynamic)
            {
                return instanceType;
            }

            // A static member reached through the type name has no instance type;
            // the receiver is the type itself.
            if (member.ContainingType is not null)
            {
                return member.ContainingType;
            }
        }

        // An unqualified call is looked up from the type that encloses the call.
        return semanticModel.GetEnclosingSymbol(expression.SpanStart, cancellationToken)
            ?.ContainingType;
    }

    private static ImmutableArray<IMethodSymbol> GetMethodsInHierarchy(
        ITypeSymbol? type,
        string memberName)
    {
        var methods = ImmutableArray.CreateBuilder<IMethodSymbol>();

        for (var currentType = type as INamedTypeSymbol;
            currentType is not null;
            currentType = currentType.BaseType)
        {
            foreach (var method in currentType.GetMembers(memberName).OfType<IMethodSymbol>())
            {
                methods.Add(method);
            }
        }

        return methods.ToImmutable();
    }

    private static bool ContainsTypeParameter(ITypeSymbol type)
    {
        return type switch
        {
            ITypeParameterSymbol => true,
            IArrayTypeSymbol array => ContainsTypeParameter(array.ElementType),
            IPointerTypeSymbol pointer => ContainsTypeParameter(pointer.PointedAtType),
            INamedTypeSymbol named => named.TypeArguments.Any(ContainsTypeParameter),
            _ => false,
        };
    }
}

