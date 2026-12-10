// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.Testing;
using System.Diagnostics.CodeAnalysis;

namespace Fixalis.Tests.CodeFixes;

public static class CodeFixTestExtensions
{
    public static async Task TestCodeFixAsync<TVerifier>(
        this CodeFixTest<TVerifier> test,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string source,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string fixedSource)
           where TVerifier : IVerifier, new()
    {
        test.TestCode = source;
        test.FixedCode = fixedSource;
        await test.RunAsync();
    }

    public static async Task TestCodeFixAsync<TVerifier>(
        this CodeFixTest<TVerifier> test,
        IReadOnlyCollection<TestSourceFile> sources,
        IReadOnlyCollection<TestSourceFile> fixedSources)
           where TVerifier : IVerifier, new()
    {
        test.TestState.Sources.AddRange(sources);
        test.FixedState.Sources.AddRange(fixedSources);
        await test.RunAsync();
    }

    public static async Task TestBatchCodeFixAsync<TVerifier>(
        this CodeFixTest<TVerifier> test,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string source,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string fixedSource)
           where TVerifier : IVerifier, new()
    {
        test.TestCode = source;
        test.FixedCode = fixedSource;
        test.BatchFixedCode = fixedSource;
        await test.RunAsync();
    }

    public static async Task TestBatchCodeFixAsync<TVerifier>(
        this CodeFixTest<TVerifier> test,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string source,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string fixOneSource,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string fixedSource)
           where TVerifier : IVerifier, new()
    {
        test.TestCode = source;
        test.FixedCode = fixOneSource;
        test.BatchFixedCode = fixedSource;
        await test.RunAsync();
    }

    public static async Task TestBatchCodeFixAsync<TVerifier>(
        this CodeFixTest<TVerifier> test,
        IReadOnlyCollection<TestSourceFile> sources,
        IReadOnlyCollection<TestSourceFile> fixedSources)
           where TVerifier : IVerifier, new()
    {
        test.TestState.Sources.AddRange(sources);
        test.FixedState.Sources.AddRange(fixedSources);
        test.BatchFixedState.Sources.AddRange(fixedSources);
        await test.RunAsync();
    }
}

