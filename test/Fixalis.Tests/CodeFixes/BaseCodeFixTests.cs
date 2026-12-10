// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Analyzers;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using RoseLynn;
using System.Diagnostics.CodeAnalysis;
using TUnit.Generated;

namespace Fixalis.Tests.CodeFixes;

public abstract class BaseCodeFixTests<TAnalyzer, TCodeFix>
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TCodeFix : CodeFixProvider, new()
{
    protected readonly CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> Test = new()
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
    };

    [Test]
    public async Task EmptyCode()
    {
        await TestCodeAsync(string.Empty);
    }

    [Test]
    public async Task EmptyCodeWithUsings()
    {
        await TestCodeAsync(
            UsingsProviderBase.Default.DefaultNecessaryUsings);
    }

    [Test]
    public async Task IsCorrectlySetup()
    {
        await CodeFixCorrectnessTestHelpers.EnsureCorrectMessages<TCodeFix>();
    }

    protected async Task TestCodeAsync(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string source)
    {
        await Test.TestCodeAsync(source);
    }

    protected async Task TestCodeFixAsync(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string source,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string fixedSource)
    {
        await Test.TestCodeFixAsync(source, fixedSource);
    }

    protected async Task TestCodeFixAsync(
        IReadOnlyCollection<TestSourceFile> sources,
        IReadOnlyCollection<TestSourceFile> fixedSources)
    {
        await Test.TestCodeFixAsync(sources, fixedSources);
    }

    protected async Task TestBatchCodeFixAsync(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string source,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string fixedSource)
    {
        await Test.TestBatchCodeFixAsync(source, fixedSource);
    }

    protected async Task TestBatchCodeFixAsync(
        IReadOnlyCollection<TestSourceFile> sources,
        IReadOnlyCollection<TestSourceFile> fixedSources)
    {
        await Test.TestBatchCodeFixAsync(sources, fixedSources);
    }

    protected async Task TestBatchCodeFixAsync(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] IReadOnlyCollection<string> sources,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] IReadOnlyCollection<string> fixedSources,
        CancellationToken cancellationToken)
    {
        if (sources.Count != fixedSources.Count)
        {
            throw new InvalidOperationException(
                """
                Cannot test the behavior of a batch fix on unnamed source files when the count is different.
                The test assumes that all files will be evaluated the same in order, and that there will not
                be any adjustments i.e. removing or adding new files.
                (The above restriction can be customized in the future, with options on how to handle each case)
                """);
        }

        var sourceFiles = await TestSourceFileHelpers.InferSourceFileNames(sources, cancellationToken);
        var fixedSourceFiles = fixedSources
            .Zip(
                sourceFiles,
                static (fixedSource, sourceFile) => new TestSourceFile(sourceFile.FileName, fixedSource))
            .ToList();
        await Test.TestBatchCodeFixAsync(sourceFiles, fixedSourceFiles);
    }

    protected async Task TestBatchCodeFixAsync(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string source,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string fixOneSource,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string fixedSource)
    {
        await Test.TestBatchCodeFixAsync(source, fixOneSource, fixedSource);
    }
}

