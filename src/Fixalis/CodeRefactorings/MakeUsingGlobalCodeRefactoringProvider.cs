// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.CodeRefactorings;

/// <summary>
/// Makes the using directive under the caret global across the project: every
/// occurrence of the namespace is removed and one `global using` is written to
/// the project's global-usings file. The title carries the semantic-safety
/// warning because widening a using can change name resolution in files that did
/// not import the namespace. There is no prompt: the action registers only when
/// the caret is on a plain namespace using, and the preview is the confirmation.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(MakeUsingGlobalCodeRefactoringProvider))]
public sealed class MakeUsingGlobalCodeRefactoringProvider
    : CodeRefactoringProvider
{
    public const string Title = "Make this using global across the project (semantic safety unproven)";
    public const string EquivalenceKey = nameof(MakeUsingGlobalCodeRefactoringProvider);

    public string CodeRefactoringTitle => Title;

    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root is null)
        {
            return;
        }

        var usingDirective = root.FindToken(context.Span.Start)
            .Parent?
            .FirstAncestorOrSelf<UsingDirectiveSyntax>();

        if (usingDirective is null
            || !GlobalUsingProjectEditor.IsPlainNamespaceUsing(usingDirective))
        {
            return;
        }

        string namespaceName = usingDirective.Name!.ToString();

        context.RegisterRefactoring(
            CodeAction.Create(
                CodeRefactoringTitle,
                cancellationToken => GlobalUsingProjectEditor.MakeGlobalAsync(
                    context.Document.Project,
                    [namespaceName],
                    cancellationToken),
                EquivalenceKey));
    }
}

