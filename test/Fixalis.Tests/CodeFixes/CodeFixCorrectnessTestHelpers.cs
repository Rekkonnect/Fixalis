// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

public static class CodeFixCorrectnessTestHelpers
{
    public static async Task EnsureCorrectMessages(CodeFixProvider codeFixProvider)
    {
        await Assert.That(codeFixProvider.FixableDiagnosticIds).IsNotEmpty();
    }

    public static async Task EnsureCorrectMessages<TCodeFix>()
        where TCodeFix : CodeFixProvider, new()
    {
        await EnsureCorrectMessages(new TCodeFix());
    }
}

