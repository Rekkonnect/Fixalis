// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Globalization;

namespace Fixalis.CodeFixes;

// FXL0018 says the null check against a non-nullable symbol is redundant. One
// honest answer is that the check is there for a reason and the declaration is
// wrong, so this fix appends '?' to the declaration's type. It is public
// because it edits one declaration in the same document as the diagnostic; a
// symbol declared in another document offers no action.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeSymbolNullableCodeFix))]
public sealed class MakeSymbolNullableCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(MakeSymbolNullableCodeFix);

    public const string TitleFormat = "Make '{0}' nullable";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0018"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document.GetSemanticModelAsync(
            context.CancellationToken);
        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var symbol = FindCheckedSymbol(
                root,
                diagnostic.Location.SourceSpan,
                semanticModel,
                context.CancellationToken);

            if (symbol is null)
            {
                continue;
            }

            var typeSyntax = FindDeclaredType(symbol, root, context.CancellationToken);
            if (typeSyntax is null or NullableTypeSyntax)
            {
                continue;
            }

            string title = string.Format(
                CultureInfo.InvariantCulture,
                TitleFormat,
                symbol.Name);

            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    cancellationToken => ApplyAsync(
                        context.Document,
                        typeSyntax,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static ISymbol? FindCheckedSymbol(
        SyntaxNode root,
        TextSpan span,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var node = root.FindNode(span, getInnermostNodeForTie: true);

        if (node.FirstAncestorOrSelf<BinaryExpressionSyntax>() is { } binary)
        {
            ExpressionSyntax checkedExpression = binary.Right.IsKind(SyntaxKind.NullLiteralExpression)
                ? binary.Left
                : binary.Left.IsKind(SyntaxKind.NullLiteralExpression)
                    ? binary.Right
                    : binary.Left;

            return Unwrap(semanticModel.GetSymbolInfo(checkedExpression, cancellationToken).Symbol);
        }

        if (node.FirstAncestorOrSelf<IsPatternExpressionSyntax>() is { } isPattern)
        {
            return Unwrap(semanticModel.GetSymbolInfo(isPattern.Expression, cancellationToken).Symbol);
        }

        return null;
    }

    private static ISymbol? Unwrap(ISymbol? symbol)
    {
        return symbol switch
        {
            ILocalSymbol or IParameterSymbol or IFieldSymbol or IPropertySymbol => symbol,
            _ => null,
        };
    }

    private static TypeSyntax? FindDeclaredType(
        ISymbol symbol,
        SyntaxNode root,
        CancellationToken cancellationToken)
    {
        var reference = symbol.DeclaringSyntaxReferences
            .FirstOrDefault(candidate => candidate.SyntaxTree == root.SyntaxTree);

        return reference?.GetSyntax(cancellationToken) switch
        {
            ParameterSyntax parameter => parameter.Type,
            PropertyDeclarationSyntax property => property.Type,
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declaration }
                => declaration.Type,
            _ => null,
        };
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        TypeSyntax typeSyntax,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var current = root.FindNode(typeSyntax.Span, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<TypeSyntax>();

        if (current is null)
        {
            return document;
        }

        // Keep the trivia on the type, and put the nullable marker before it so
        // 'string' becomes 'string?' rather than 'string ?'.
        var nullable = SyntaxFactory.NullableType(current.WithoutTrailingTrivia())
            .WithTrailingTrivia(current.GetTrailingTrivia());

        return document.WithSyntaxRoot(root.ReplaceNode(current, nullable));
    }
}

