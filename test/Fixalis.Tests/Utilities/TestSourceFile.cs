// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis.Text;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Fixalis.Tests.Utilities;

public sealed record class TestSourceFile(
    string FileName,
    [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
    string Source)
{
    public SourceText SourceText { get; } = SourceText.From(Source, Encoding.Unicode);
}

