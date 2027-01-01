// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Composition;

namespace Fixalis.CodeRefactorings;

/// <summary>
/// Adds or removes the nullable annotation on the type reference under the
/// caret. It works on reference types, nullable value types and unconstrained
/// type parameters, and declines pointers, <c>dynamic</c>, ref structs and a
/// context with nullable annotations disabled.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(NullabilityAnnotationCodeRefactoringProvider))]
public sealed class NullabilityAnnotationCodeRefactoringProvider
    : CodeRefactoringProvider
{
    public const string AddTitle = "Add the nullable annotation";
    public const string RemoveTitle = "Remove the nullable annotation";
    public const string EquivalenceKey = nameof(NullabilityAnnotationCodeRefactoringProvider);

    public string CodeRefactoringTitle => AddTitle;

    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root is null)
        {
            return;
        }

        var type = FindAnnotatedType(root, context.Span.Start);
        if (type is null)
        {
            return;
        }

        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        if (semanticModel is null)
        {
            return;
        }

        if (type is NullableTypeSyntax nullableType)
        {
            context.RegisterRefactoring(
                CodeAction.Create(
                    RemoveTitle,
                    cancellationToken => ReplaceAsync(
                        context.Document, nullableType,
                        nullableType.ElementType
                            .WithLeadingTrivia(nullableType.GetLeadingTrivia())
                            .WithTrailingTrivia(nullableType.GetTrailingTrivia()),
                        cancellationToken),
                    EquivalenceKey));
            return;
        }

        var symbol = semanticModel.GetTypeInfo(type, context.CancellationToken).Type;
        if (symbol is null || !CanAddAnnotation(symbol, type, semanticModel))
        {
            return;
        }

        context.RegisterRefactoring(
            CodeAction.Create(
                AddTitle,
                cancellationToken => ReplaceAsync(
                    context.Document, type,
                    SyntaxFactory.NullableType(type.WithoutTrivia())
                        .WithTriviaFrom(type),
                    cancellationToken),
                EquivalenceKey));
    }

    private static TypeSyntax? FindAnnotatedType(SyntaxNode root, int position)
    {
        SyntaxNode? node = root.FindToken(position).Parent;
        TypeSyntax? type = null;

        while (node is TypeSyntax current)
        {
            type = current;
            node = current.Parent;
        }

        return type;
    }

    private static bool CanAddAnnotation(
        ITypeSymbol symbol,
        TypeSyntax type,
        SemanticModel semanticModel)
    {
        if (symbol.TypeKind is TypeKind.Pointer
            or TypeKind.FunctionPointer
            or TypeKind.Dynamic
            or TypeKind.Error)
        {
            return false;
        }

        if (symbol.IsRefLikeType
            || symbol.SpecialType is SpecialType.System_Void)
        {
            return false;
        }

        if (symbol.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T)
        {
            return false;
        }

        // A nullable value type works in any context, while the annotation on a
        // reference type or a type parameter needs annotations enabled.
        if (symbol.IsValueType)
        {
            return true;
        }

        var nullableContext = semanticModel.GetNullableContext(type.SpanStart);
        return nullableContext is NullableContext.AnnotationsEnabled
            or NullableContext.Enabled;
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        TypeSyntax type,
        TypeSyntax replacement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(root.ReplaceNode(type, replacement));
    }
}

