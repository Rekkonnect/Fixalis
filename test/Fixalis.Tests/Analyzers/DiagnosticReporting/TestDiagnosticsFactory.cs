// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;

namespace Fixalis.Tests.Analyzers.DiagnosticReporting;

internal static class TestDiagnosticsFactory
{
    private static FxltDiagnosticDescriptorStorage Storage
        => Singleton<FxltDiagnosticDescriptorStorage>.Instance;

    public static Diagnostic CreateFXLT0010(Location location)
    {
        return Diagnostic.Create(
            Storage[0010]!,
            location);
    }
}

