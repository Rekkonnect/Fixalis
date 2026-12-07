// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities;

[ImportedGaryonUtility]
public sealed class AssertionException(
    string? message = null,
    string argumentExpression = "<none>")
    : Exception($"{message ?? DefaultMessage} (argument: {argumentExpression})")
{
    public const string DefaultMessage = "Expected a non-null value";

    public string ArgumentExpression { get; } = argumentExpression;
}

