// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using RoseLynn;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Fixalis.Tests.Analyzers;

public abstract class BaseDiagnosticTests<TAnalyzer>
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    protected readonly CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = new()
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
    };

    [Test]
    public async Task EmptyCode()
    {
        await Test.TestCodeAsync(string.Empty);
    }

    [Test]
    public async Task EmptyCodeWithUsings()
    {
        await Test.TestCodeAsync(
            UsingsProviderBase.Default.DefaultNecessaryUsings);
    }

    protected async Task TestCodeAsync(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] string source)
    {
        await Test.TestCodeAsync(source);
    }

    protected async Task TestCodeAsync(
        IReadOnlyCollection<TestSourceFile> sources)
    {
        await Test.TestCodeAsync(sources);
    }

    protected async Task TestCodeAsync(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)] IReadOnlyCollection<string> sources,
        CancellationToken cancellationToken)
    {
        var files = await TestSourceFileHelpers.InferSourceFileNames(sources, cancellationToken);
        await TestCodeAsync(files); 
    }
}


