// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Fixalis.CodeFixes;

/// <summary>
/// Infers names for unnamed tuple fields. The vocabulary is deliberately tiny:
/// <c>Key</c>, <c>Number</c>, <c>Value</c>, <c>Text</c> and <c>Id</c>.
///
/// The scorer is shared by the field-naming fix and by the tuple extraction
/// fix, because an extracted record needs the same field names the tuple would
/// have received.
/// </summary>
/// <remarks>
/// Rules, in order:
/// <list type="bullet">
/// <item>a hint already present on the declaration or the initializer wins;</item>
/// <item>the first item is key/value/id when its type can carry an identifier:
/// <c>Key</c> in a key-shaped member, <c>Id</c> otherwise;</item>
/// <item>an integral item is <c>Number</c>, a textual item is <c>Text</c>, an
/// identifier-shaped item such as <see cref="Guid"/> is <c>Id</c>;</item>
/// <item>everything else is <c>Value</c>;</item>
/// <item>a numeric suffix is appended only when two names would collide.</item>
/// </list>
/// </remarks>
internal static class TupleFieldNameScorer
{
    public const string KeyName = "Key";
    public const string NumberName = "Number";
    public const string ValueName = "Value";
    public const string TextName = "Text";
    public const string IdName = "Id";

    private static readonly string[] KeyContextFragments =
    [
        "key",
        "lookup",
        "index",
        "map",
        "dict",
        "entry",
    ];

    public static ImmutableArray<string> Score(
        IReadOnlyList<ITypeSymbol> elementTypes,
        IReadOnlyList<string?> hintedNames,
        string memberName)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        var names = new string[elementTypes.Count];

        for (int i = 0; i < names.Length; i++)
        {
            string? hint = i < hintedNames.Count ? hintedNames[i] : null;
            if (hint is null || !SyntaxFacts.IsValidIdentifier(hint) || !used.Add(hint))
            {
                continue;
            }

            names[i] = hint;
        }

        bool keyContext = IsKeyContext(memberName);

        for (int i = 0; i < names.Length; i++)
        {
            if (names[i] is not null)
            {
                continue;
            }

            string baseName = ChooseBaseName(elementTypes[i], i == 0, keyContext);
            names[i] = Disambiguate(baseName, used);
        }

        return [.. names];
    }

    private static string ChooseBaseName(
        ITypeSymbol type,
        bool isFirst,
        bool keyContext)
    {
        if (isFirst && IsIdentifierCapable(type))
        {
            return keyContext ? KeyName : IdName;
        }

        if (IsNumeric(type))
        {
            return NumberName;
        }

        if (IsTextual(type))
        {
            return TextName;
        }

        if (IsIdentifierLike(type))
        {
            return IdName;
        }

        return ValueName;
    }

    private static string Disambiguate(string baseName, HashSet<string> used)
    {
        if (used.Add(baseName))
        {
            return baseName;
        }

        int suffix = 2;
        while (!used.Add(baseName + suffix))
        {
            suffix++;
        }

        return baseName + suffix;
    }

    private static bool IsKeyContext(string memberName)
    {
        return KeyContextFragments.Any(fragment =>
            memberName.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsIdentifierCapable(ITypeSymbol type)
    {
        return IsTextual(type) || IsNumeric(type) || IsIdentifierLike(type);
    }

    private static bool IsTextual(ITypeSymbol type)
    {
        return type.SpecialType is SpecialType.System_String or SpecialType.System_Char;
    }

    private static bool IsNumeric(ITypeSymbol type)
    {
        return type.SpecialType
            is SpecialType.System_Byte
            or SpecialType.System_SByte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64;
    }

    private static bool IsIdentifierLike(ITypeSymbol type)
    {
        return type.ToDisplayString() == "System.Guid";
    }
}

