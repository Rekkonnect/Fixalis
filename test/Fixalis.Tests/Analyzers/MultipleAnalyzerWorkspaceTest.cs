// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Fixalis.Tests.Analyzers;

public sealed class MultipleAnalyzerWorkspaceTest
{
    private readonly AdhocWorkspace _workspace;
    private readonly ImmutableArray<DiagnosticAnalyzer> _analyzers;

    public AdhocWorkspace Workspace => _workspace;

    private MultipleAnalyzerWorkspaceTest(
        AdhocWorkspace workspace,
        ImmutableArray<DiagnosticAnalyzer> analyzers)
    {
        _workspace = workspace;
        _analyzers = analyzers;
    }

    public async Task<ImmutableArray<Diagnostic>> RunAnalyzers(
        CancellationToken cancellationToken)
    {
        var projects = _workspace.CurrentSolution.Projects;
        var totalDiagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        foreach (var project in projects)
        {
            var diagnostics = await GetDiagnostics(project);
            totalDiagnostics.AddRange(diagnostics);
        }

        return totalDiagnostics.ToImmutable();

        async Task<ImmutableArray<Diagnostic>> GetDiagnostics(Project project)
        {
            var compilation = await project.GetCompilationAsync(cancellationToken);
            var withAnalyzers = compilation?.WithAnalyzers(_analyzers);
            if (withAnalyzers is null)
            {
                return [];
            }
            return await withAnalyzers.GetAllDiagnosticsAsync(cancellationToken);
        }
    }

    public static MultipleAnalyzerWorkspaceTest Create(
        ImmutableArray<DiagnosticAnalyzer> analyzers)
    {
        var workspace = new AdhocWorkspace();

        var references = CompilationReferences.Runnable;

        var project = ProjectInfo.Create(
            id: ProjectId.CreateNewId(),
            version: VersionStamp.Create(),
            name: nameof(MultipleAnalyzerWorkspaceTest),
            assemblyName: nameof(MultipleAnalyzerWorkspaceTest),
            language: LanguageNames.CSharp)
            .WithMetadataReferences(references)
            .WithCompilationOptions(new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary));

        var updatedSolution = workspace
            .CurrentSolution
            .AddProject(project)
            .AddAnalyzerReference(new AnalyzerImageReference(analyzers))
            ;

        workspace.TryApplyChanges(updatedSolution);

        return new(workspace, analyzers);
    }
}

