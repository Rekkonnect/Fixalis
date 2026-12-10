// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

public static class SymbolExtensions
{
    public static bool HasFullName(
        this INamespaceSymbol @namespace,
        params Span<string> names)
    {
        var current = @namespace;
        for (int i = names.Length - 1; i >= 0; i--)
        {
            if (current is null)
            {
                return false;
            }

            if (current.Name != names[i])
            {
                return false;
            }

            current = current.ContainingNamespace;
        }

        return current.IsGlobalNamespace;
    }

    public static bool HasFullName(
        this ITypeSymbol type,
        params Span<string> names)
    {
        var current = type;
        for (int i = names.Length - 1; i >= 0; i--)
        {
            if (current is null)
            {
                return false;
            }

            if (current.Name != names[i])
            {
                return false;
            }

            current = current.ContainingType;
        }

        return current.ContainingType is null;
    }

    public static bool HasQualifiedName(
        this INamespaceSymbol? @namespace,
        ReadOnlySpan<char> qualified)
    {
        if (@namespace is null)
        {
            return qualified.Length is 0;
        }

        var current = @namespace;
        var remaining = qualified;
        while (remaining.Length > 0)
        {
            if (current is null)
            {
                return false;
            }

            _ = remaining.SplitOnceRight('.', out var next, out var currentName);

            if (!current.Name.AsSpan().SequenceEqual(currentName))
            {
                return false;
            }

            remaining = next;
            current = current.ContainingNamespace;
        }

        return current.IsGlobalNamespace;
    }

    public static bool HasQualifiedName(
        this ITypeSymbol? type,
        ReadOnlySpan<char> qualified)
    {
        if (type is null)
        {
            return qualified.Length is 0;
        }

        var current = type;
        var remaining = qualified;
        while (remaining.Length > 0)
        {
            if (current is null)
            {
                return false;
            }

            _ = remaining.SplitOnceRight('.', out var next, out var currentName);

            if (!current.Name.AsSpan().SequenceEqual(currentName))
            {
                return false;
            }

            remaining = next;
            current = current.ContainingType;
        }

        return current is not null;
    }

    public static bool HasQualifiedName(
        this INamespaceSymbol? @namespace,
        string? qualified)
    {
        return @namespace.HasQualifiedName(qualified.AsSpan());
    }

    public static bool HasQualifiedName(
        this ITypeSymbol? type,
        string? qualified)
    {
        return type.HasQualifiedName(qualified.AsSpan());
    }

    // Replace with Garyon's enumerate recursive, and also use RoseLynn's existing extension
    public static IEnumerable<ITypeSymbol> AllBaseTypesAndSelf(
        this ITypeSymbol type)
    {
        yield return type;

        var @base = type;
        while (true)
        {
            @base = @base.BaseType;
            if (@base is null)
            {
                yield break;
            }

            yield return @base;
        }
    }
}

