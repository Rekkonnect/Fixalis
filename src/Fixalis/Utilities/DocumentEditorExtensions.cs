// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities.General;
using Fixalis.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Editing;
using FixalisSyntaxNodeExtensions = Fixalis.Core.Utilities.SyntaxNodeExtensions;

namespace Fixalis.Utilities;

[ImportedRoseLynnUtility]
public static class DocumentEditorExtensions
{
    extension(DocumentEditor editor)
    {
        public DocumentId DocumentId => editor.OriginalDocument.Id;

        /// <summary>
        /// Annotates the containing declarations of the given nodes with the
        /// specified annotation kind and value. Each distinct declaration syntax is
        /// only annotated once.
        /// </summary>
        /// <param name="nodes">
        /// The nodes whose containing declarations to annotate.
        /// </param>
        /// <returns>
        /// A document containing the annotated declarations.
        /// </returns>
        /// <remarks>
        /// Only the first declaration container of the node is annotated; outer
        /// containers are ignored. For instance, one node being contained in a
        /// local function will only cause that local function to be annotated,
        /// while the outer method containing the local function is not annotated.
        /// <br/>
        /// The outer declaration is not prevented from being annotated however, so
        /// if multiple nodes are passed, each within all nested containers of an
        /// outer method, each corresponding container will be properly annotated.
        /// <br/>
        /// Example:
        /// <code>
        /// void Outer()
        /// {
        ///     Test(); // pass this node
        ///
        ///     void Inner()
        ///     {
        ///         Test2(); // pass this node also
        ///     }
        /// }
        /// </code>
        /// In the above example assume we receive both the Test() and Test2()
        /// member invocation syntax nodes; we will annotate both the Inner() and
        /// Outer() method declaration nodes, since they both directly contain nodes
        /// that were requested to have their container methods annotated.
        /// <br/>
        /// If only the Test2() invocation node was passed, then only Inner() would
        /// be annotated, and Outer() would not.
        /// </remarks>
        public DocumentEditor AnnotateContainingDeclarations(
            string annotationKind,
            string annotationValue,
            IReadOnlyCollection<SyntaxNode> nodes)
        {
            if (nodes.Count is 0)
            {
                return editor;
            }

            var declarations = nodes.Select(FixalisSyntaxNodeExtensions.GetContainingDeclaration)
                .WhereNotNull()
                .Distinct()
                .ToList()
                ;

            return editor.AnnotateNodes(
                declarations,
                annotationKind,
                annotationValue);
        }

        public DocumentEditor AnnotateNode(SyntaxNode node, SyntaxAnnotation annotation)
        {
            editor.ReplaceNode(node, node.WithAdditionalAnnotations(annotation));
            return editor;
        }

        public DocumentEditor AnnotateNodes(
            IReadOnlyCollection<SyntaxNode> nodes,
            string annotationKind,
            string annotationValue)
        {
            foreach (var node in nodes)
            {
                editor.AnnotateNode(node, new SyntaxAnnotation(annotationKind, annotationValue));
            }
            return editor;
        }

        public DocumentEditor ReplaceNodes(
            IEnumerable<SyntaxNode> oldNodes,
            Func<SyntaxNode, SyntaxNode> computeReplacementNode)
        {
            foreach (var oldNode in oldNodes)
            {
                editor.ReplaceNode(oldNode, computeReplacementNode(oldNode));
            }
            return editor;
        }
    }
}

