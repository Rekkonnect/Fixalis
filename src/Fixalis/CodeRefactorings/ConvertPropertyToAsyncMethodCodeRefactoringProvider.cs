// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;
using System.Composition;

namespace Fixalis.CodeRefactorings;

/// <summary>
/// Converts a getter whose declared type is awaitable into a parameterless
/// method named <c>GetXAsync</c>. The body is moved verbatim: a getter whose
/// declared type is awaitable must already produce that awaitable type, so the
/// method returns the task and its callers gain a visible await. A property
/// whose type is not awaitable (for example <c>public string Value =&gt; Load();</c>)
/// is refused, because wrapping synchronous work in a completed task buys
/// nothing.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(ConvertPropertyToAsyncMethodCodeRefactoringProvider))]
public sealed class ConvertPropertyToAsyncMethodCodeRefactoringProvider
    : CodeRefactoringProvider
{
    public const string Title = "Convert the getter to an async method";
    public const string EquivalenceKey = nameof(ConvertPropertyToAsyncMethodCodeRefactoringProvider);

    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);

        if (root is null || semanticModel is null)
        {
            return;
        }

        var property = root.FindNode(context.Span, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<PropertyDeclarationSyntax>();

        if (property is null || !CanConvert(property, semanticModel))
        {
            return;
        }

        context.RegisterRefactoring(
            CodeAction.Create(
                Title,
                cancellationToken => ConvertAsync(
                    context.Document,
                    property.Span,
                    cancellationToken),
                EquivalenceKey));
    }

    private static bool CanConvert(
        PropertyDeclarationSyntax property,
        SemanticModel semanticModel)
    {
        if (property.Modifiers.Any(SyntaxKind.AbstractKeyword)
            || property.Modifiers.Any(SyntaxKind.VirtualKeyword)
            || property.Modifiers.Any(SyntaxKind.OverrideKeyword)
            || property.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return false;
        }

        if (semanticModel.GetDeclaredSymbol(property)?.Type is not INamedTypeSymbol declaredType
            || AwaitableTypeHelpers.GetAwaitableTypeInfo(declaredType) is null)
        {
            return false;
        }

        if (property.ExpressionBody is not null)
        {
            return true;
        }

        if (property.AccessorList?.Accessors is not [AccessorDeclarationSyntax accessor]
            || !accessor.IsKind(SyntaxKind.GetAccessorDeclaration))
        {
            return false;
        }

        return accessor.ExpressionBody is not null
            || accessor.Body?.Statements.Count > 0;
    }

    private static async Task<Document> ConvertAsync(
        Document document,
        Microsoft.CodeAnalysis.Text.TextSpan propertySpan,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        var text = await document.GetTextAsync(cancellationToken);

        if (root is null)
        {
            return document;
        }

        var property = root.FindNode(propertySpan, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<PropertyDeclarationSyntax>();

        if (property is null)
        {
            return document;
        }

        string methodName = GetMethodName(property.Identifier.ValueText);

        if (property.ExpressionBody is not null)
        {
            string prefix = text.ToString(TextSpan.FromBounds(
                property.SpanStart,
                property.Identifier.SpanStart));
            string suffix = text.ToString(TextSpan.FromBounds(
                property.Identifier.Span.End,
                property.Span.End));

            return document.WithText(text.WithChanges(new TextChange(
                property.Span,
                $"{prefix}{methodName}(){suffix}")));
        }

        if (property.AccessorList?.Accessors is [AccessorDeclarationSyntax
            {
                ExpressionBody: { } accessorExpressionBody,
            }])
        {
            string prefix = text.ToString(TextSpan.FromBounds(
                property.SpanStart,
                property.Identifier.SpanStart));
            string expression = accessorExpressionBody.Expression.ToFullString().Trim();

            return document.WithText(text.WithChanges(new TextChange(
                property.Span,
                $"{prefix}{methodName}() {expression};")));
        }

        if (property.AccessorList?.Accessors is not [AccessorDeclarationSyntax accessor])
        {
            return document;
        }

        var method = SyntaxFactory.MethodDeclaration(
                property.Type,
                SyntaxFactory.Identifier(methodName))
            .WithParameterList(SyntaxFactory.ParameterList())
            .WithModifiers(property.Modifiers)
            .WithAttributeLists(property.AttributeLists)
            .WithBody(accessor.Body)
            .WithLeadingTrivia(property.GetLeadingTrivia())
            .WithTrailingTrivia(property.GetTrailingTrivia());

        var annotatedMethod = method.WithAdditionalAnnotations(Formatter.Annotation);
        var updatedDocument = document.WithSyntaxRoot(
            root.ReplaceNode(property, annotatedMethod));

        var formatted = await Formatter.FormatAsync(
            updatedDocument,
            Formatter.Annotation,
            cancellationToken: cancellationToken);

        var originalText = await document.GetTextAsync(cancellationToken);
        if (originalText.ToString().Contains("\r\n", StringComparison.Ordinal))
        {
            return formatted;
        }

        // The formatter emits the platform's newline. A file written with LF
        // only must keep it, so normalize the formatted text back.
        var formattedText = await formatted.GetTextAsync(cancellationToken);
        return formatted.WithText(
            SourceText.From(
                formattedText.ToString().Replace("\r\n", "\n"),
                formattedText.Encoding));
    }

    private static string GetMethodName(string propertyName)
    {
        if (propertyName.EndsWith("Async", StringComparison.Ordinal))
        {
            return $"Get{propertyName}";
        }

        return $"Get{propertyName}Async";
    }
}

