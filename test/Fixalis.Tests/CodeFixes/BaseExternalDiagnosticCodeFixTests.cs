// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Analyzers.DiagnosticReporting;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public abstract class BaseExternalDiagnosticCodeFixTests<TCodeFix>
    : BaseCodeFixTests<NoOpAnalyzer, TCodeFix>
    where TCodeFix : CodeFixProvider, new();

