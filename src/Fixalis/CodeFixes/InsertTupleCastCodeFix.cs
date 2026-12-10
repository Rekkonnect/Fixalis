// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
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
/// Inserts an explicit cast to the tuple type expected at the conversion site.
/// The cast names the field names the caller intends, and the analyzer treats
/// that explicit tuple cast as an intentional rename.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InsertTupleCastCodeFix))]
public sealed class InsertTupleCastCodeFix
    : CodeFixProvider
{
    public const string Title = "Insert a cast to the expected tuple field names";
    public const string EquivalenceKey = nameof(InsertTupleCastCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0024"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root is null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken);
        if (semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(diagnostic.Location.SourceSpan);
            var expression = node switch
            {
                ArgumentSyntax argument => argument.Expression,
                _ => node.FirstAncestorOrSelf<ExpressionSyntax>(),
            };

            if (expression is null)
            {
                continue;
            }

            var typeInfo = semanticModel.GetTypeInfo(expression, context.CancellationToken);
            var convertedTuple = FindTargetTupleType(
                    semanticModel,
                    expression,
                    context.CancellationToken)
                ?? typeInfo.ConvertedType as INamedTypeSymbol;

            if (convertedTuple is not { IsTupleType: true })
            {
                continue;
            }

            string tupleTypeName = convertedTuple.ToMinimalDisplayString(
                semanticModel,
                expression.SpanStart);

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => InsertCastAsync(
                        context.Document,
                        expression,
                        tupleTypeName,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static INamedTypeSymbol? FindTargetTupleType(
        SemanticModel semanticModel,
        ExpressionSyntax expression,
        CancellationToken cancellationToken)
    {
        var operation = semanticModel.GetOperation(expression, cancellationToken)?.Parent;

        return operation switch
        {
            IArgumentOperation argument
                => argument.Parameter?.Type as INamedTypeSymbol,
            IConversionOperation conversion
                => conversion.Type as INamedTypeSymbol,
            _ => null,
        } is { IsTupleType: true } tuple
            ? tuple
            : null;
    }

    private static async Task<Document> InsertCastAsync(
        Document document,
        ExpressionSyntax expression,
        string tupleTypeName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var castType = SyntaxFactory.ParseTypeName(tupleTypeName);
        var operand = expression.Kind() is SyntaxKind.IdentifierName
            or SyntaxKind.SimpleMemberAccessExpression
            or SyntaxKind.InvocationExpression
            or SyntaxKind.ElementAccessExpression
            or SyntaxKind.ParenthesizedExpression
            ? expression.WithoutTrivia()
            : SyntaxFactory.ParenthesizedExpression(expression.WithoutTrivia());

        var replacement = SyntaxFactory.CastExpression(castType, operand)
            .WithTriviaFrom(expression);

        var newRoot = root.ReplaceNode(expression, replacement);
        return document.WithSyntaxRoot(newRoot);
    }
}

