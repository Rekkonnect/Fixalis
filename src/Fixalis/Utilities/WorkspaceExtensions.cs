// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Utilities;

[ImportedRoseLynnUtility]
public static class WorkspaceExtensions
{
    public static async Task<IReadOnlyCollection<SyntaxNode>> GetSyntaxRootsInSolution(
        this Solution solution, CancellationToken cancellationToken)
    {
        return await solution.Projects
            .SelectMany(s => s.Documents)
            .GetAllNotNullNodes(cancellationToken)
            ;
    }

    public static async Task<IReadOnlyCollection<SyntaxNode>> GetSyntaxRootsInProject(
        this Project project, CancellationToken cancellationToken)
    {
        return await project.Documents
            .GetAllNotNullNodes(cancellationToken);
    }
}

