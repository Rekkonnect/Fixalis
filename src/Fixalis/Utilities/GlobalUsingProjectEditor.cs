// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Text;

namespace Fixalis.Utilities;

/// <summary>
/// Applies the global-usings rewrite to a project. Every plain namespace using
/// of the selected namespaces is removed and one `global using` per namespace is
/// added to the project's global-usings file, which is `_GlobalUsings.cs` when
/// no file contains only global usings. The target selection is shared with
/// <c>MoveGlobalUsingCodeFix</c> so both actions land in the same file.
/// </summary>
public static class GlobalUsingProjectEditor
{
    public const string GlobalUsingsFileName = "_GlobalUsings.cs";

    public static bool IsGlobalUsing(UsingDirectiveSyntax usingDirective)
    {
        return usingDirective.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword);
    }

    public static bool IsPlainNamespaceUsing(UsingDirectiveSyntax usingDirective)
    {
        return !IsGlobalUsing(usingDirective)
            && !usingDirective.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
            && usingDirective.Alias is null
            && usingDirective.Name is not null;
    }

    public static string GetLineEnding(SourceText text)
    {
        return text.ToString().Contains("\r\n") ? "\r\n" : "\n";
    }

    public static IReadOnlyList<GlobalUsingText> GetGlobalUsings(
        IReadOnlyList<UsingDirectiveSyntax> globalUsings,
        SourceText sourceText)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var movedUsings = new List<GlobalUsingText>(globalUsings.Count);

        foreach (var globalUsing in globalUsings)
        {
            string key = globalUsing.ToString().Trim();
            if (!keys.Add(key))
            {
                continue;
            }

            movedUsings.Add(new GlobalUsingText(
                key,
                sourceText.ToString(globalUsing.Span).Trim()));
        }

        return movedUsings;
    }

    public static async Task<Document?> FindGlobalUsingsDocumentAsync(
        Project project,
        DocumentId? excludedDocumentId,
        CancellationToken cancellationToken)
    {
        var candidates = new List<Document>();

        foreach (var document in project.Documents)
        {
            if (document.Id == excludedDocumentId)
            {
                continue;
            }

            if (await IsGlobalUsingsOnlyDocumentAsync(document, cancellationToken))
            {
                candidates.Add(document);
            }
        }

        foreach (var candidate in candidates)
        {
            if (candidate.Name == GlobalUsingsFileName)
            {
                return candidate;
            }
        }

        return candidates
            .OrderBy(static document => document.FilePath ?? document.Name, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    public static Solution CreateGlobalUsingsDocument(
        Solution solution,
        ProjectId projectId,
        IReadOnlyList<GlobalUsingText> usings,
        string lineEnding,
        Encoding? encoding)
    {
        string content = BuildUsingsText(
            usings.Select(static movedUsing => movedUsing.Text).ToArray(),
            lineEnding,
            startsOnNewLine: true,
            endsWithLineBreak: true);

        return solution.AddDocument(
            DocumentId.CreateNewId(projectId),
            GlobalUsingsFileName,
            SourceText.From(content, encoding),
            filePath: GlobalUsingsFileName);
    }

    public static async Task<Solution> AddUsingsAsync(
        Solution solution,
        Document target,
        IReadOnlyList<GlobalUsingText> usings,
        string lineEnding,
        CancellationToken cancellationToken)
    {
        var root = await target.GetSyntaxRootAsync(cancellationToken);
        if (root is not CompilationUnitSyntax compilationUnit
            || compilationUnit.Usings.Count == 0)
        {
            return solution;
        }

        var existingKeys = new HashSet<string>(
            compilationUnit.Usings.Select(static directive => directive.ToString().Trim()),
            StringComparer.Ordinal);

        var missingUsings = usings
            .Where(movedUsing => !existingKeys.Contains(movedUsing.Key))
            .Select(static movedUsing => movedUsing.Text)
            .ToArray();

        if (missingUsings.Length == 0)
        {
            return solution;
        }

        var targetText = await target.GetTextAsync(cancellationToken);
        var lastUsingLine = targetText.Lines.GetLineFromPosition(
            compilationUnit.Usings.Last().Span.End);

        bool startsOnNewLine = lastUsingLine.EndIncludingLineBreak > lastUsingLine.End;
        bool endsWithLineBreak = lastUsingLine.EndIncludingLineBreak < targetText.Length
            || startsOnNewLine;

        string insertion = BuildUsingsText(
            missingUsings,
            lineEnding,
            startsOnNewLine,
            endsWithLineBreak);

        return solution.WithDocumentText(
            target.Id,
            targetText.WithChanges(new TextChange(
                new TextSpan(lastUsingLine.EndIncludingLineBreak, 0),
                insertion)));
    }

    public static Solution RemoveUsings(
        Solution solution,
        DocumentId documentId,
        CompilationUnitSyntax root,
        IReadOnlyList<UsingDirectiveSyntax> usings)
    {
        var newRoot = root.RemoveNodes(usings, SyntaxRemoveOptions.KeepNoTrivia);
        return newRoot is null
            ? solution
            : solution.WithDocumentSyntaxRoot(documentId, newRoot);
    }

    /// <summary>
    /// Makes every selected namespace global across the project in one solution
    /// edit: the occurrences are removed from every source file and the
    /// directives are written once, into the global-usings file.
    /// </summary>
    public static async Task<Solution> MakeGlobalAsync(
        Project project,
        IReadOnlyCollection<string> namespaces,
        CancellationToken cancellationToken)
    {
        var solution = project.Solution;
        if (namespaces.Count is 0)
        {
            return solution;
        }

        var occurrences = new List<(DocumentId DocumentId, CompilationUnitSyntax Root, UsingDirectiveSyntax[] Usings)>();
        string? lineEnding = null;

        foreach (var document in project.Documents)
        {
            if (await document.GetSyntaxRootAsync(cancellationToken) is not CompilationUnitSyntax root)
            {
                continue;
            }

            if (GeneratedCodeHelpers.IsGenerated(root.SyntaxTree))
            {
                continue;
            }

            var matchingUsings = root.Usings
                .Where(directive =>
                    IsPlainNamespaceUsing(directive)
                    && namespaces.Contains(directive.Name!.ToString()))
                .ToArray();

            if (matchingUsings.Length is 0)
            {
                continue;
            }

            lineEnding ??= GetLineEnding(await document.GetTextAsync(cancellationToken));
            occurrences.Add((document.Id, root, matchingUsings));
        }

        if (occurrences.Count is 0)
        {
            return solution;
        }

        var globalUsings = namespaces
            .OrderBy(static namespaceName => namespaceName, StringComparer.Ordinal)
            .Select(static namespaceName => new GlobalUsingText(
                $"global using {namespaceName};",
                $"global using {namespaceName};"))
            .ToArray();

        string lineEndingValue = lineEnding ?? "\n";
        var target = await FindGlobalUsingsDocumentAsync(
            project,
            excludedDocumentId: null,
            cancellationToken);

        solution = target is null
            ? CreateGlobalUsingsDocument(
                solution,
                project.Id,
                globalUsings,
                lineEndingValue,
                encoding: null)
            : await AddUsingsAsync(
                solution,
                target,
                globalUsings,
                lineEndingValue,
                cancellationToken);

        foreach (var occurrence in occurrences)
        {
            solution = RemoveUsings(
                solution,
                occurrence.DocumentId,
                occurrence.Root,
                occurrence.Usings);
        }

        return solution;
    }

    private static async Task<bool> IsGlobalUsingsOnlyDocumentAsync(
        Document document,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is not CompilationUnitSyntax compilationUnit)
        {
            return false;
        }

        return compilationUnit.Members.Count == 0
            && compilationUnit.Usings.Count > 0
            && compilationUnit.Usings.All(IsGlobalUsing);
    }

    private static string BuildUsingsText(
        IReadOnlyCollection<string> usings,
        string lineEnding,
        bool startsOnNewLine,
        bool endsWithLineBreak)
    {
        if (usings.Count is 0)
        {
            return string.Empty;
        }

        string prefix = startsOnNewLine ? string.Empty : lineEnding;
        string content = string.Join(lineEnding, usings);
        return endsWithLineBreak
            ? prefix + content + lineEnding
            : prefix + content;
    }
}

/// <summary>
/// One `global using` line: the key identifies the declaration for duplicate
/// detection and the text is what the target document receives.
/// </summary>
public readonly record struct GlobalUsingText(string Key, string Text);

