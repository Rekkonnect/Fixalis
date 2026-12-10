// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core;
using Microsoft.CodeAnalysis;

namespace Fixalis.Tests.Utilities;

// dotnet/roslyn:/src/Workspaces/SharedUtilitiesAndExtensions/Compiler/Core/EmbeddedLanguages/PredefinedEmbeddedLanguageClassifierNames.cs
[ImportedRoseLynnUtility]
internal static class PredefinedEmbeddedLanguageNames
{
    public const string Regex = nameof(Regex);

    public const string Json = nameof(Json);

    public const string CSharpTest = $"{LanguageNames.CSharp}-Test";
}

