// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

// CS8175 says a ref local cannot be used inside an anonymous function, a local
// function or a query. The storage a ref points at can outlive the function's
// frame, so the capture is rejected. Two actions keep the aliasing explicit:
//  - write-back: copy the ref into a temp, let the function use the temp, and
//    assign back after each direct invocation; only when nothing else reads the
//    ref local, so there is no stale window;
//  - formal parameter: stop capturing and take the ref as a parameter, which is
//    sound whenever every reference to the function is a direct invocation.
// A method-group reference, a lambda capture or a reference used through another
// expression offers no action.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RefLocalCaptureCodeFix))]
public sealed class RefLocalCaptureCodeFix
    : CodeFixProvider
{
    public const string WriteBackEquivalenceKey
        = nameof(RefLocalCaptureCodeFix) + ".WriteBack";

    public const string FormalRefEquivalenceKey
        = nameof(RefLocalCaptureCodeFix) + ".FormalRef";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["CS8175"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        var text = await context.Document.GetTextAsync(context.CancellationToken);

        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            if (FindPlan(diagnostic, root, semanticModel, text, context.CancellationToken)
                is not { } plan)
            {
                continue;
            }

            if (!plan.ReadOutsideLocalFunction && plan.AllInvocationsAreStatements)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        "Copy the ref into a local and write it back",
                        cancellationToken => ApplyWriteBackAsync(
                            context.Document, plan, cancellationToken),
                        WriteBackEquivalenceKey),
                    diagnostic);
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Pass the ref as a parameter",
                    cancellationToken => ApplyFormalRefAsync(
                        context.Document, plan, cancellationToken),
                    FormalRefEquivalenceKey),
                diagnostic);
        }
    }

    private static FixPlan? FindPlan(
        Diagnostic diagnostic,
        SyntaxNode root,
        SemanticModel semanticModel,
        SourceText text,
        CancellationToken cancellationToken)
    {
        var reference = root
            .FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<IdentifierNameSyntax>();

        if (reference is null
            || semanticModel.GetSymbolInfo(reference, cancellationToken).Symbol
                is not ILocalSymbol { IsRef: true } local
            || local.DeclaringSyntaxReferences is not [var declarationReference])
        {
            return null;
        }

        if (declarationReference.GetSyntax(cancellationToken)
            is not VariableDeclaratorSyntax { Initializer.Value: RefExpressionSyntax } declarator
            || declarator.Parent is not VariableDeclarationSyntax
            {
                Type: RefTypeSyntax refType,
                Parent: LocalDeclarationStatementSyntax declaration,
            })
        {
            return null;
        }

        if (reference.FirstAncestorOrSelf<LocalFunctionStatementSyntax>() is not { } localFunction)
        {
            return null;
        }

        if (localFunction.Parent is not BlockSyntax containingBlock)
        {
            return null;
        }

        var localFunctionSymbol = semanticModel.GetDeclaredSymbol(
            localFunction, cancellationToken);

        if (localFunctionSymbol is null)
        {
            return null;
        }

        var invocations = new List<InvocationExpressionSyntax>();

        foreach (var node in containingBlock.DescendantNodes())
        {
            if (node is not IdentifierNameSyntax identifier
                || !SymbolEqualityComparer.Default.Equals(
                    semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol,
                    localFunctionSymbol))
            {
                continue;
            }

            if (identifier.Parent is not InvocationExpressionSyntax invocation
                || invocation.Expression != identifier)
            {
                return null;
            }

            invocations.Add(invocation);
        }

        if (invocations.Count is 0)
        {
            return null;
        }

        bool allInvocationsAreStatements = invocations.All(
            invocation => invocation.Parent is ExpressionStatementSyntax);

        var referencesInsideFunction = localFunction.DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Where(identifier => SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol,
                local))
            .ToArray();

        if (referencesInsideFunction.Length is 0)
        {
            return null;
        }

        bool readOutsideFunction = containingBlock.DescendantNodes()
            .Where(node => !localFunction.Span.Contains(node.Span))
            .OfType<IdentifierNameSyntax>()
            .Any(identifier => SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol,
                local));

        string newLine = GetNewLine(text);
        string declarationIndentation = GetIndentation(text, declaration.SpanStart);
        string refTypeText = refType.Type.ToString().Trim();
        string localName = local.Name;

        var invocationSites = allInvocationsAreStatements
            ? invocations
                .Select(invocation => GetWriteBackSite(
                    (ExpressionStatementSyntax)invocation.Parent!,
                    text))
                .ToArray()
            : [];

        return new FixPlan(
            declaration.Span,
            declarationIndentation,
            refTypeText,
            localName,
            referencesInsideFunction.Select(identifier => identifier.Span).ToArray(),
            invocationSites,
            localFunction.ParameterList,
            invocations.Select(invocation => invocation.ArgumentList).ToArray(),
            newLine,
            readOutsideFunction,
            allInvocationsAreStatements);
    }

    private static async Task<Document> ApplyWriteBackAsync(
        Document document,
        FixPlan plan,
        CancellationToken cancellationToken)
    {
        var changes = new List<TextChange>
        {
            new(
                new TextSpan(plan.DeclarationSpan.End, 0),
                $"{plan.NewLine}{plan.DeclarationIndentation}var local = {plan.LocalName};"),
        };

        changes.AddRange(plan.ReferenceSpans
            .Select(span => new TextChange(span, "local")));

        string indentation = plan.InvocationSites[0].Indentation;

        changes.AddRange(plan.InvocationSites.Select(site => new TextChange(
            new TextSpan(site.InsertionPosition, 0),
            $"{plan.NewLine}{indentation}{plan.LocalName} = local;")));

        return await ApplyChangesAsync(document, changes, cancellationToken);
    }

    private static async Task<Document> ApplyFormalRefAsync(
        Document document,
        FixPlan plan,
        CancellationToken cancellationToken)
    {
        var changes = new List<TextChange>();

        string parameter = plan.LocalFunctionParameters.Parameters.Count is 0
            ? $"ref {plan.RefTypeText} target"
            : $"ref {plan.RefTypeText} target, ";

        changes.Add(new TextChange(
            new TextSpan(plan.LocalFunctionParameters.OpenParenToken.Span.End, 0),
            parameter));

        changes.AddRange(plan.ReferenceSpans
            .Select(span => new TextChange(span, "target")));

        foreach (var argumentList in plan.ArgumentLists)
        {
            string argument = argumentList.Arguments.Count is 0
                ? $"ref {plan.LocalName}"
                : $"ref {plan.LocalName}, ";

            changes.Add(new TextChange(
                new TextSpan(argumentList.OpenParenToken.Span.End, 0),
                argument));
        }

        return await ApplyChangesAsync(document, changes, cancellationToken);
    }

    private static async Task<Document> ApplyChangesAsync(
        Document document,
        List<TextChange> changes,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken);
        var ordered = changes
            .OrderBy(change => change.Span.Start)
            .ThenBy(change => change.Span.Length)
            .ToArray();

        return document.WithText(text.WithChanges(ordered));
    }

    private static InvocationSite GetWriteBackSite(
        ExpressionStatementSyntax statement,
        SourceText text)
    {
        // An invocation used as the unbraced body of a for or if statement has
        // no block to hold the write-back. Place it after the outermost
        // embedded statement so the assignment runs once, not per iteration.
        StatementSyntax target = statement;

        while (target.Parent is not BlockSyntax and not null)
        {
            if (target.Parent is not StatementSyntax parentStatement)
            {
                break;
            }

            target = parentStatement;
        }

        return new InvocationSite(
            target.Span.End,
            GetIndentation(text, target.SpanStart));
    }

    private static string GetIndentation(SourceText text, int position)
    {
        var line = text.Lines.GetLineFromPosition(position);
        string before = text.ToString(TextSpan.FromBounds(line.Start, position));

        return before.Trim().Length is 0 ? before : string.Empty;
    }

    private static string GetNewLine(SourceText text)
    {
        return text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";
    }

    private readonly record struct InvocationSite(
        int InsertionPosition,
        string Indentation);

    private sealed record FixPlan(
        TextSpan DeclarationSpan,
        string DeclarationIndentation,
        string RefTypeText,
        string LocalName,
        TextSpan[] ReferenceSpans,
        InvocationSite[] InvocationSites,
        ParameterListSyntax LocalFunctionParameters,
        ArgumentListSyntax[] ArgumentLists,
        string NewLine,
        bool ReadOutsideLocalFunction,
        bool AllInvocationsAreStatements);
}

