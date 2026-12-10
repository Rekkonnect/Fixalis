// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis;

/// <summary>
/// Denotes that the member uses reflection on private members of another assembly
/// which is unsafe and prone to breaks when the assemblies are updated.
/// </summary>
public sealed class PrivateReflectionAttribute(string? details = null)
    : Attribute
{
    public string? Details { get; set; } = details;
}

