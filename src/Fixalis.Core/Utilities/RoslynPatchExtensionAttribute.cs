// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities;

/// <summary>
/// Denotes that the declaration is a Roslyn patch extension, intending to
/// patch a buggy behavior that is constraining our beautiful Fixalis.
/// If only Roslyn had truly correct and reliable APIs
/// </summary>
public sealed class RoslynPatchExtensionAttribute(string version) : Attribute
{
    public string Version { get; } = version;
}

