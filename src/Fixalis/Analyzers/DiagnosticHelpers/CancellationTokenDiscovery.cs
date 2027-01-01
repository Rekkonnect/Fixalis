// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Analyzers.DiagnosticHelpers;

/// <summary>
/// Resolves the cancellation tokens that a call site can pass. The analyzer and
/// the code fix share this rule, so the reported diagnostic and the offered
/// action can never disagree about which token is selected.
/// </summary>
/// <remarks>
/// The candidates are the instance members of the containing type when the
/// context is not static, the static members of it, the reachable
/// CancellationToken parameters and locals, and the token members of those
/// variables. A token reached through a simple name is passed directly; a token
/// reached through an instance has to be revealed as a local first.
/// </remarks>
internal static class CancellationTokenDiscovery
{
    public const string CancellationTokenMetadataName = "System.Threading.CancellationToken";

    public static bool IsCancellationTokenType(ITypeSymbol type)
    {
        return type.ToDisplayString() == CancellationTokenMetadataName;
    }

    /// <summary>
    /// Returns the only reachable token at <paramref name="position"/>, or
    /// <see langword="null"/> when none or several tokens are reachable.
    /// Choosing between several tokens is the application's cancellation design,
    /// so that decision is left to the user.
    /// </summary>
    public static CancellationTokenCandidate? FindSingleCandidate(
        SemanticModel semanticModel,
        int position,
        CancellationToken cancellationToken)
    {
        var candidates = FindCandidates(semanticModel, position, cancellationToken);
        return candidates.Count == 1 ? candidates[0] : null;
    }

    public static List<CancellationTokenCandidate> FindCandidates(
        SemanticModel semanticModel,
        int position,
        CancellationToken cancellationToken)
    {
        var enclosingSymbol = semanticModel.GetEnclosingSymbol(position, cancellationToken);
        if (enclosingSymbol is null)
        {
            return [];
        }

        var candidates = new List<CancellationTokenCandidate>();
        var seenExpressions = new HashSet<string>(StringComparer.Ordinal);
        bool isStaticContext = enclosingSymbol.IsStatic;

        foreach (var symbol in semanticModel.LookupSymbols(position))
        {
            switch (symbol)
            {
                case ILocalSymbol local:
                    AddCandidateVariable(
                        candidates, seenExpressions, semanticModel, enclosingSymbol,
                        local.Name, local.Type, isInstanceMember: false, isStaticContext);
                    break;

                case IParameterSymbol parameter:
                    AddCandidateVariable(
                        candidates, seenExpressions, semanticModel, enclosingSymbol,
                        parameter.Name, parameter.Type, isInstanceMember: false, isStaticContext);
                    break;

                case IFieldSymbol field when !field.IsImplicitlyDeclared:
                    AddCandidateVariable(
                        candidates, seenExpressions, semanticModel, enclosingSymbol,
                        field.Name, field.Type, isInstanceMember: !field.IsStatic, isStaticContext);
                    break;

                case IPropertySymbol property when property.Parameters.Length == 0:
                    AddCandidateVariable(
                        candidates, seenExpressions, semanticModel, enclosingSymbol,
                        property.Name, property.Type, isInstanceMember: !property.IsStatic, isStaticContext);
                    break;
            }
        }

        return candidates;
    }

    private static void AddCandidateVariable(
        List<CancellationTokenCandidate> candidates,
        HashSet<string> seenExpressions,
        SemanticModel semanticModel,
        ISymbol enclosingSymbol,
        string accessName,
        ITypeSymbol type,
        bool isInstanceMember,
        bool isStaticContext)
    {
        if (isInstanceMember && isStaticContext)
        {
            return;
        }

        if (IsCancellationTokenType(type))
        {
            AddCandidate(candidates, seenExpressions, new CancellationTokenCandidate(
                AccessExpression: accessName,
                RequiresReveal: false,
                LocalName: accessName));
            return;
        }

        if (type is not INamedTypeSymbol namedType)
        {
            return;
        }

        foreach (var member in namedType.GetMembers())
        {
            ITypeSymbol? memberType = member switch
            {
                IFieldSymbol field when !field.IsStatic && !field.IsImplicitlyDeclared
                    => field.Type,
                IPropertySymbol property when !property.IsStatic && property.Parameters.Length == 0
                    => property.Type,
                _ => null,
            };

            if (memberType is null || !IsCancellationTokenType(memberType))
            {
                continue;
            }

            if (!IsAccessible(semanticModel, enclosingSymbol, member))
            {
                continue;
            }

            string accessExpression = $"{accessName}.{member.Name}";
            AddCandidate(candidates, seenExpressions, new CancellationTokenCandidate(
                AccessExpression: accessExpression,
                RequiresReveal: true,
                LocalName: CreateLocalName(accessName, member.Name)));
        }
    }

    private static void AddCandidate(
        List<CancellationTokenCandidate> candidates,
        HashSet<string> seenExpressions,
        CancellationTokenCandidate candidate)
    {
        if (seenExpressions.Add(candidate.AccessExpression))
        {
            candidates.Add(candidate);
        }
    }

    private static bool IsAccessible(SemanticModel semanticModel, ISymbol enclosingSymbol, ISymbol member)
    {
        if (member.DeclaredAccessibility is Accessibility.Private or Accessibility.ProtectedAndInternal)
        {
            return false;
        }

        ISymbol within = enclosingSymbol.ContainingType is { } containingType
            ? containingType
            : semanticModel.Compilation.Assembly;

        return semanticModel.Compilation.IsSymbolAccessibleWithin(member, within);
    }

    private static string CreateLocalName(string receiverName, string memberName)
    {
        string trimmedReceiver = receiverName.TrimStart('@', '_');
        if (trimmedReceiver.Length == 0)
        {
            trimmedReceiver = receiverName;
        }

        string name = trimmedReceiver + memberName;
        return char.ToLowerInvariant(name[0]) + name.Substring(1);
    }
}

/// <summary>
/// A token that a call site can pass. <see cref="RequiresReveal"/> is set when
/// the token is reached through an instance, so the fix has to reveal it as a
/// local variable before passing it.
/// </summary>
internal sealed record class CancellationTokenCandidate(
    string AccessExpression,
    bool RequiresReveal,
    string LocalName);

