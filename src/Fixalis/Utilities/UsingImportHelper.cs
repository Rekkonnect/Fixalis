// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Immutable;
using System.Linq;

namespace Fixalis.Utilities;

/// <summary>
/// Resolves the spelling of a named type introduced by a code fix and imports
/// its namespace when only the missing using prevented the simple name from
/// binding. A fully qualified spelling is kept only when the simple name is
/// genuinely shadowed or ambiguous at the use site.
/// </summary>
internal readonly record struct TypeReferenceResolution(
    string Text,
    string? NamespaceToImport);

internal static class UsingImportHelper
{
    public static bool IsPlainUsingOf(UsingDirectiveSyntax directive, string @namespace)
    {
        return directive.Alias is null
            && !directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
            && directive.Name?.ToFullString().Trim() == @namespace;
    }

    /// <summary>
    /// Appends a plain using directive for <paramref name="namespace"/> unless
    /// the compilation unit already has a plain top-level using for it. The
    /// line ending of the document is preserved.
    /// </summary>
    public static CompilationUnitSyntax AddUsing(CompilationUnitSyntax unit, string @namespace)
    {
        if (unit.Usings.Any(directive => IsPlainUsingOf(directive, @namespace)))
        {
            return unit;
        }

        string newLine = unit.ToFullString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";

        var directive = SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(@namespace))
            .WithTrailingTrivia(
                unit.Usings.Count > 0
                    ? SyntaxFactory.TriviaList(SyntaxFactory.EndOfLine(newLine))
                    : SyntaxFactory.TriviaList(
                        SyntaxFactory.EndOfLine(newLine),
                        SyntaxFactory.EndOfLine(newLine)));

        return unit.Usings.Count == 0
            ? unit.WithUsings(SyntaxFactory.SingletonList(directive))
            : unit.WithUsings(unit.Usings.Add(directive));
    }

    /// <summary>
    /// Chooses the spelling for <paramref name="target"/> at
    /// <paramref name="position"/>:
    /// <list type="bullet">
    /// <item>the simple name when it already binds to the target;</item>
    /// <item>the simple name plus the namespace to import when only the missing
    /// using prevents the simple name from binding;</item>
    /// <item>the shortest qualified spelling when a symbol with the same simple
    /// name shadows or competes with the target at the use site.</item>
    /// </list>
    /// </summary>
    /// <param name="expressionReceiver">
    /// True when the type name is used as an expression receiver, where a local,
    /// parameter or member with the same name can also shadow the type. False
    /// for a type-only context such as a catch clause.
    /// </param>
    public static TypeReferenceResolution ResolveNamedType(
        SemanticModel semanticModel,
        int position,
        INamedTypeSymbol target,
        bool expressionReceiver)
    {
        string simpleName = target.Name;
        if (BindsToType(semanticModel, position, simpleName, target))
        {
            return new TypeReferenceResolution(simpleName, null);
        }

        bool hasNamespace = !target.ContainingNamespace.IsGlobalNamespace;
        string namespaceName = hasNamespace
            ? target.ContainingNamespace.ToDisplayString()
            : string.Empty;

        if (!HasConflictingSymbol(
            semanticModel,
            position,
            simpleName,
            target,
            expressionReceiver))
        {
            return new TypeReferenceResolution(
                simpleName,
                hasNamespace ? namespaceName : null);
        }

        return ResolveQualifiedFallback(
            semanticModel,
            position,
            target,
            hasNamespace ? namespaceName + "." + simpleName : simpleName);
    }

    /// <summary>
    /// Resolves a qualified spelling for a type whose simple name is shadowed or
    /// ambiguous. Prefers <c>Namespace.Type</c> when it still binds to the
    /// target and falls back to <c>global::Namespace.Type</c> only when the
    /// outer namespace name is shadowed as well.
    /// </summary>
    private static TypeReferenceResolution ResolveQualifiedFallback(
        SemanticModel semanticModel,
        int position,
        INamedTypeSymbol target,
        string qualifiedName)
    {
        if (BindsToType(semanticModel, position, qualifiedName, target))
        {
            return new TypeReferenceResolution(qualifiedName, null);
        }

        return new TypeReferenceResolution("global::" + qualifiedName, null);
    }

    private static bool BindsToType(
        SemanticModel semanticModel,
        int position,
        string typeText,
        INamedTypeSymbol target)
    {
        var info = semanticModel.GetSpeculativeSymbolInfo(
            position,
            SyntaxFactory.ParseTypeName(typeText),
            SpeculativeBindingOption.BindAsTypeOrNamespace);
        return SymbolEqualityComparer.Default.Equals(info.Symbol, target);
    }

    private static bool HasConflictingSymbol(
        SemanticModel semanticModel,
        int position,
        string simpleName,
        INamedTypeSymbol target,
        bool expressionReceiver)
    {
        if (LooksConflicting(
            semanticModel.LookupNamespacesAndTypes(position, name: simpleName),
            simpleName,
            target))
        {
            return true;
        }

        return expressionReceiver
            && LooksConflicting(
                semanticModel.LookupSymbols(position, name: simpleName),
                simpleName,
                target);
    }

    private static bool LooksConflicting(
        ImmutableArray<ISymbol> symbols,
        string simpleName,
        INamedTypeSymbol target)
    {
        foreach (ISymbol symbol in symbols)
        {
            if (string.Equals(symbol.Name, simpleName, StringComparison.Ordinal)
                && !SymbolEqualityComparer.Default.Equals(symbol, target))
            {
                return true;
            }
        }

        return false;
    }
}

