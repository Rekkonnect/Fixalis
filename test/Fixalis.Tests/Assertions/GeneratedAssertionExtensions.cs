// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using System.ComponentModel;
using TUnit.Assertions.Attributes;

namespace Fixalis.Tests.Assertions;

public static class GeneratedAssertionExtensions
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    [GenerateAssertion(ExpectationMessage = "to be not null")]
    public static bool IsPositive(this LocalizableString value)
    {
        if (value is null)
            return true;

        var underlying = (string?)value;
        return underlying is null;
    }
}

