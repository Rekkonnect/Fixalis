// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

/// <summary>
/// Extracts the tuple shape into a named record and rewrites every usage. The
/// new type is a <c>record struct</c> for a value tuple and a <c>record class</c>
/// for <see cref="Tuple{T1, T2}"/>; it is named after the member or parameter
/// that declares the shape and placed in the deepest common namespace of the
/// usages.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ExtractTupleTypeCodeFix))]
public sealed class ExtractTupleTypeCodeFix
    : CodeFixProvider
{
    public const string Title = TupleTypeExtraction.Title;
    public const string EquivalenceKey = TupleTypeExtraction.EquivalenceKey;

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0021"];

    // The fix adds a document and rewrites every usage of the shape, so its
    // spans overlap with the spans of the other tuple diagnostics.
    public override FixAllProvider? GetFixAllProvider()
        => null;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken);
        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(
                diagnostic.Location.SourceSpan,
                getInnermostNodeForTie: true);

            if (!TryResolveTupleType(
                node,
                semanticModel,
                context.CancellationToken,
                out var tupleType,
                out var reportedTypeNode))
            {
                continue;
            }

            var apply = await TupleTypeExtraction.TryCreateApplyActionAsync(
                context.Document,
                tupleType,
                reportedTypeNode,
                TupleTypeExtraction.GetHintName(node),
                context.CancellationToken);

            if (apply is null)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    _ => apply(),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static bool TryResolveTupleType(
        SyntaxNode node,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out ITypeSymbol tupleType,
        out SyntaxNode? reportedTypeNode)
    {
        tupleType = null!;
        reportedTypeNode = null;

        var tupleTypeSyntax = node as TupleTypeSyntax
            ?? node.FirstAncestorOrSelf<TupleTypeSyntax>();

        if (tupleTypeSyntax is not null
            && !tupleTypeSyntax.Ancestors().OfType<TupleTypeSyntax>().Any()
            && semanticModel.GetTypeInfo(tupleTypeSyntax, cancellationToken).Type
                is INamedTypeSymbol { IsTupleType: true } declaredTuple)
        {
            tupleType = declaredTuple;
            reportedTypeNode = tupleTypeSyntax;
            return true;
        }

        if (node is IdentifierNameSyntax { Identifier.ValueText: "var" }
            && GetImplicitlyTypedLocal(node, semanticModel, cancellationToken) is { } local
            && local.Type is INamedTypeSymbol { IsTupleType: true } inferredTuple)
        {
            tupleType = inferredTuple;
            reportedTypeNode = node;
            return true;
        }

        return false;
    }

    private static ILocalSymbol? GetImplicitlyTypedLocal(
        SyntaxNode node,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (node.Parent is VariableDeclarationSyntax declaration)
        {
            var declarator = declaration.Variables.FirstOrDefault();
            return declarator is null
                ? null
                : semanticModel.GetDeclaredSymbol(declarator, cancellationToken) as ILocalSymbol;
        }

        if (node.FirstAncestorOrSelf<ForEachStatementSyntax>() is { } forEachStatement
            && semanticModel.GetOperation(forEachStatement, cancellationToken)
                is IForEachLoopOperation forEachLoop)
        {
            return forEachLoop.Locals.FirstOrDefault();
        }

        if (node.FirstAncestorOrSelf<DeclarationExpressionSyntax>() is
            {
                Designation: SingleVariableDesignationSyntax designation,
            })
        {
            return semanticModel.GetDeclaredSymbol(designation, cancellationToken) as ILocalSymbol;
        }

        return null;
    }
}

