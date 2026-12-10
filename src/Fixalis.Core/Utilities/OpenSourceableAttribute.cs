// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities;

/// <summary>
/// Denotes that the declaration is a possible open-source utility, with an
/// optional package name that it may come after.
/// </summary>
[Obsolete("Not used.")]
public sealed class OpenSourceableAttribute(string packageName) : Attribute
{
    public string PackageName { get; } = packageName;
}

