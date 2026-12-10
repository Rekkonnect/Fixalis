// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

public sealed class AnalyzerPurityTests
{
    [Test]
    public async Task AnalyzerAssembly_DoesNotReferenceLicensing()
    {
        var assembly = typeof(FixalisDiagnosticAnalyzer).Assembly;

        var referencedAssemblies = assembly
            .GetReferencedAssemblies()
            .Select(static reference => reference.Name)
            .ToList();

        await Assert.That(referencedAssemblies)
            .DoesNotContain("Fixalis.Licensing");

        await Assert.That(assembly.GetType("Fixalis.Analyzers.LicenseImposableAnalyzer"))
            .IsNull();
        await Assert.That(assembly.GetType("Fixalis.Analyzers.LicenseDependentReporter"))
            .IsNull();
        await Assert.That(assembly.GetType("Fixalis.Analyzers.DispatchingAnalysisContext"))
            .IsNull();
    }
}

