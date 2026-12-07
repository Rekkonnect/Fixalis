// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Fixalis.Tests.Utilities;

public static class RoslynWorkspaceTestHelpers
{
    public static async Task<(AdhocWorkspace Workspace, Document Document)> CreateDocumentAsync(
        string source,
        CancellationToken cancellationToken,
        string fileName = "Test.cs")
    {
        var workspace = CreateWorkspace();
        var document = AddDocument(workspace, source, fileName);
        _ = await document.GetSyntaxRootAsync(cancellationToken);
        return (workspace, document);
    }

    public static AdhocWorkspace CreateWorkspace()
    {
        return new AdhocWorkspace();
    }

    public static Document AddDocument(
        this AdhocWorkspace workspace,
        string source,
        string fileName = "Test.cs")
    {
        var projectId = ProjectId.CreateNewId();
        var documentId = DocumentId.CreateNewId(projectId, fileName);
        var solution = workspace.CurrentSolution
            .AddProject(projectId, "TestProject", "TestProject", LanguageNames.CSharp)
            .WithProjectParseOptions(
                projectId, new CSharpParseOptions(LanguageVersion.Preview))
            .WithProjectCompilationOptions(
                projectId, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddMetadataReferences(projectId, CompilationReferences.Runnable)
            .AddDocument(documentId, fileName, SourceText.From(source), filePath: fileName);

        if (!workspace.TryApplyChanges(solution))
        {
            throw new InvalidOperationException("Could not apply the test solution to the workspace");
        }

        return workspace.CurrentSolution.GetDocument(documentId)
            ?? throw new InvalidOperationException("Could not find the added document");
    }
}

