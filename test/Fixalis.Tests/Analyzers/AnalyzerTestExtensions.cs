// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.Testing;
using System.Diagnostics.CodeAnalysis;

namespace Fixalis.Tests.Analyzers;

public static class AnalyzerTestExtensions
{
    extension<TVerifier>(AnalyzerTest<TVerifier> test)
        where TVerifier : IVerifier, new()
    {
        public async Task TestCodeAsync(
            [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
            string source)
        {
            test.TestCode = source;
            await test.RunAsync();
        }

        public async Task TestCodeAsync(
            IReadOnlyCollection<TestSourceFile> sources)
        {
            test.TestState.Sources.AddRange(sources);
            await test.RunAsync();
        }
    }
}

