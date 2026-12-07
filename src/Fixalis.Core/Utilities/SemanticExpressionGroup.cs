// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using System.Collections.Immutable;

namespace Fixalis.Core.Utilities;

public sealed class SemanticExpressionGroup(
    IEqualityComparer<IOperation?> operationEqualityComparer)
{
    private readonly Dictionary<IOperation, List<SyntaxNode>> _groups = new(operationEqualityComparer);

    // This API should be changed -- instead of copying into an immutable collection, prefer
    // downcasting onto the common implementable interfaces
    public ImmutableDictionary<IOperation, ImmutableArray<SyntaxNode>> GetGroups()
    {
        return _groups.ToImmutableDictionary(s => s.Key, s => s.Value.ToImmutableArray());
    }

    /// <returns>
    /// <see langword="true"/> if the syntax could be associated with an operation,
    /// otherwise false.
    /// </returns>
    public bool Register(
        SyntaxNode node,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        var operation = model.GetOperation(node, cancellationToken);
        if (operation is null)
        {
            return false;
        }
        _groups.Add(operation, node);
        return true;
    }

    public void RegisterNodes(
        IReadOnlyList<SyntaxNode> nodes,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        foreach (var node in nodes)
        {
            var model = compilation.GetSemanticModel(node.SyntaxTree);
            Register(node, model, cancellationToken);
        }
    }
}

