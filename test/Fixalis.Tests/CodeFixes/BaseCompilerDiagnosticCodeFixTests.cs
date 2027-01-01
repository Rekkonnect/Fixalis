// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Fixalis.Tests.CodeFixes;

/// <summary>
/// Code-fix tests whose diagnostic comes from the compiler or a toolchain
/// analyzer instead of a Fixalis analyzer. The provider names the toolchain id
/// in its FixableDiagnosticIds and the markup names the same id, for example
/// {|CS0618:OldApi()|}.
/// </summary>
public abstract class BaseCompilerDiagnosticCodeFixTests<TCodeFix>
    where TCodeFix : CodeFixProvider, new()
{
    protected readonly CSharpCodeFixTest<NoOpDiagnosticAnalyzer, TCodeFix, DefaultVerifier> Test = new()
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net90,

        // The toolchain ids a Fixalis code fix targets are often warnings, and
        // CS0618 and CS0612 are. The default, CompilerDiagnostics.Errors, never
        // surfaces them to the provider, so the harness opts into warnings.
        CompilerDiagnostics = CompilerDiagnostics.Warnings,
    };

    protected BaseCompilerDiagnosticCodeFixTests()
    {
        // Warning-level compiler diagnostics include CS1591 for every public type
        // in a fixture. Parsing documentation keeps the fixtures free of that
        // noise without suppressing any diagnostic id.
        Test.SolutionTransforms.Add(static (solution, projectId) =>
        {
            var project = solution.GetProject(projectId);
            if (project?.CompilationOptions is not CSharpCompilationOptions options)
                return solution;

            return solution.WithProjectCompilationOptions(
                projectId,
                options.WithSpecificDiagnosticOptions(
                    options.SpecificDiagnosticOptions.SetItem(
                        "CS1591",
                        ReportDiagnostic.Suppress)));
        });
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
}

/// <summary>
/// Reports nothing. It exists so a code-fix test can run against a diagnostic
/// that no Fixalis analyzer produces.
/// </summary>
// The agent-based test host instantiates the analyzer this code-fix test names,
// so the type has to carry the export attribute. This test assembly is not an
// analyzer package, which is what RS1036, RS1038 and RS1041 report.
#pragma warning disable RS1036, RS1038, RS1041

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoOpDiagnosticAnalyzer
    : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray<DiagnosticDescriptor>.Empty;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
    }
}

#pragma warning restore RS1036, RS1038, RS1041

