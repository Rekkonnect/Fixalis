// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities.General;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Editing;

namespace Fixalis.Core.Utilities;

/// <summary>
/// An editor for making changes to multiple documents in a solution.
/// </summary>
/// <remarks>
/// This is an adaptation of Roslyn's <see cref="SolutionEditor"/>,
/// improving flexibility for most common editing purposes.
/// </remarks>
public class FixSolutionEditor(Solution solution)
{
    private readonly Dictionary<DocumentId, DocumentEditor> _documentEditors = [];
    private readonly Dictionary<DocumentId, DocumentChange> _documentChanges = [];

    private Solution _current = solution;

    /// <summary>
    /// The <see cref="Solution"/> that was specified when the <see cref="SolutionEditor"/> was constructed.
    /// </summary>
    public Solution OriginalSolution { get; } = solution;

    /// <summary>
    /// The latest computed <see cref="Solution"/> after possible sets of cahnges from the underlying
    /// document editors.
    /// </summary>
    public Solution CurrentSolution => _current;

    /// <summary>
    /// Gets the <see cref="DocumentId"/> that contains this syntax node.
    /// Both <see cref="CurrentSolution"/> and <see cref="OriginalSolution"/> will be searched.
    /// </summary>
    public DocumentId? GetDocumentId(SyntaxNode node)
    {
        return GetDocumentId(node.SyntaxTree);
    }

    /// <summary>
    /// Gets the <see cref="DocumentId"/> that contains this syntax tree.
    /// Both <see cref="CurrentSolution"/> and <see cref="OriginalSolution"/> will be searched.
    /// </summary>
    public DocumentId? GetDocumentId(SyntaxTree tree)
    {
        return CurrentSolution.GetDocumentId(tree)
            ?? OriginalSolution.GetDocumentId(tree);
    }

    /// <summary>
    /// Gets the <see cref="DocumentEditor"/> for the corresponding <see cref="SyntaxNode"/>,
    /// if the node is part of any of the solution's documents.
    /// </summary>
    public async Task<DocumentEditor?> GetDocumentEditorAsync(
        SyntaxNode node,
        CancellationToken cancellationToken = default)
    {
        var documentId = GetDocumentId(node);
        if (documentId is null)
        {
            return null;
        }
        return await GetDocumentEditorAsync(documentId, cancellationToken).NoContext;
    }

    /// <summary>
    /// Gets the <see cref="DocumentEditor"/> for the corresponding <see cref="SyntaxTree"/>,
    /// if the node is part of any of the solution's documents.
    /// </summary>
    public async Task<DocumentEditor?> GetDocumentEditorAsync(
        SyntaxTree tree,
        CancellationToken cancellationToken = default)
    {
        var documentId = GetDocumentId(tree);
        if (documentId is null)
        {
            return null;
        }
        return await GetDocumentEditorAsync(documentId, cancellationToken).NoContext;
    }

    /// <summary>
    /// Gets the <see cref="DocumentEditor"/> for the corresponding <see cref="DocumentId"/>.
    /// </summary>
    public async Task<DocumentEditor> GetDocumentEditorAsync(
        DocumentId id,
        CancellationToken cancellationToken = default)
    {
        if (!_documentEditors.TryGetValue(id, out var editor))
        {
            var document = _current.GetDocument(id)
                ?? throw new ArgumentException($"Document with ID '{id}' does not exist in the current solution.");

            editor = await DocumentEditor.CreateAsync(document, cancellationToken).NoContext;
            _documentEditors.Add(id, editor);

            if (!_documentChanges.ContainsKey(id))
            {
                _documentChanges[id] = new DocumentEditorChange(document, editor);
            }
        }

        return editor;
    }

    public void SetDocumentRoot(DocumentId documentId, SyntaxNode newRoot)
    {
        var document = _current.GetDocument(documentId)
            ?? throw new ArgumentException($"Document with ID '{documentId}' does not exist in the current solution.");
        _documentChanges[documentId] = new SyntaxRootChange(document, newRoot);
    }

    /// <summary>
    /// Calculates the changed solution. Does not update the <see cref="CurrentSolution"/>.
    /// </summary>
    public Solution CalculateChangedSolution()
    {
        var changedSolution = _current;

        foreach (var documentChange in _documentChanges.Values)
        {
            var currentDocument = changedSolution.GetDocument(documentChange.OriginalDocument.Id);
            FixalisAssert.NotNull(currentDocument, "Document must exist in the current solution.");
            var newDocument = documentChange.GetNewDocument(currentDocument);
            changedSolution = newDocument.Project.Solution;
        }

        return changedSolution;
    }

    /// <summary>
    /// Applies the changes to the solution and updates the <see cref="CurrentSolution"/>
    /// property, returning the updated solution.
    /// </summary>
    /// <returns>The updated solution, which is the effective value of <see cref="CurrentSolution"/>.</returns>
    public Solution ApplySolutionChanges()
    {
        _current = CalculateChangedSolution();
        CancelChanges();
        return _current;
    }

    /// <summary>
    /// Overwrites the current solution with the specified one, and cancels all pending
    /// document changes.
    /// </summary>
    /// <param name="solution">The solution to replace the underlying with.</param>
    public void SetSolution(Solution solution)
    {
        _current = solution;
        CancelChanges();
    }

    /// <summary>
    /// Discards all pending document changes.
    /// </summary>
    public void CancelChanges()
    {
        _documentEditors.Clear();
        _documentChanges.Clear();
    }

    private abstract class DocumentChange(
        Document originalDocument)
    {
        public Document OriginalDocument { get; } = originalDocument;

        public abstract Document GetNewDocument(Document currentDocument);
    }

    private sealed class DocumentEditorChange(
        Document originalDocument,
        DocumentEditor documentEditor)
        : DocumentChange(originalDocument)
    {
        public override Document GetNewDocument(Document currentDocument)
        {
            return currentDocument.WithSyntaxRoot(documentEditor.GetChangedRoot());
        }
    }

    private sealed class SyntaxRootChange(
        Document originalDocument,
        SyntaxNode newRoot)
        : DocumentChange(originalDocument)
    {
        public override Document GetNewDocument(Document currentDocument)
        {
            return currentDocument.WithSyntaxRoot(newRoot);
        }
    }
}

