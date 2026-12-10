// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;

namespace Fixalis.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeDynamicAccessSafeCodeFix))]
public sealed class MakeDynamicAccessSafeCodeFix : CodeFixProvider
{
    private const string UseConcreteTypeEquivalenceKey = "UseConcreteType";
    private const string GuardWithTryCatchEquivalenceKey = "GuardWithTryCatch";

    private static readonly ImmutableArray<string> _fixableDiagnosticIds = ["FXL0029"];

    public sealed override ImmutableArray<string> FixableDiagnosticIds => _fixableDiagnosticIds;

    public sealed override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }

    public sealed override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken)
            .ConfigureAwait(false);
        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken)
            .ConfigureAwait(false);
        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(
                diagnostic.Location.SourceSpan,
                getInnermostNodeForTie: true);

            var concreteType = TryGetConcreteTypeReplacement(
                node, semanticModel, context.CancellationToken);
            if (concreteType is not null)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        "Use concrete type (semantic safety unproven)",
                        cancellationToken => ApplyConcreteTypeAsync(
                            context.Document,
                            concreteType.Value.TypeSyntax,
                            concreteType.Value.TypeName,
                            cancellationToken),
                        equivalenceKey: UseConcreteTypeEquivalenceKey),
                    diagnostic);
            }

            var statement = node.FirstAncestorOrSelf<ExpressionStatementSyntax>();
            if (statement?.Parent is BlockSyntax
                && !IsInsideTryBlock(statement))
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        "Guard with try/catch (semantic safety unproven)",
                        cancellationToken => ApplyTryCatchAsync(
                            context.Document, statement, cancellationToken),
                        equivalenceKey: GuardWithTryCatchEquivalenceKey),
                    diagnostic);
            }
        }
    }

    private static ConcreteTypeReplacement? TryGetConcreteTypeReplacement(
        SyntaxNode node,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var receiver = GetReceiver(node);
        if (receiver is null)
        {
            return null;
        }

        if (semanticModel.GetSymbolInfo(receiver, cancellationToken).Symbol
            is not ILocalSymbol { Type.TypeKind: TypeKind.Dynamic } local)
        {
            return null;
        }

        var declarator = local.DeclaringSyntaxReferences
            .FirstOrDefault()?
            .GetSyntax(cancellationToken) as VariableDeclaratorSyntax;
        if (declarator?.Initializer?.Value is null
            || declarator.Parent is not VariableDeclarationSyntax declaration
            || declaration.Type is null)
        {
            return null;
        }

        var initializerType = semanticModel
            .GetTypeInfo(declarator.Initializer.Value, cancellationToken)
            .Type;
        if (initializerType is null || initializerType.TypeKind is TypeKind.Dynamic)
        {
            return null;
        }

        string typeName = initializerType.ToMinimalDisplayString(
            semanticModel, declaration.Type.SpanStart);
        return new(declaration.Type, typeName);
    }

    private static ExpressionSyntax? GetReceiver(SyntaxNode node)
    {
        switch (node)
        {
            case MemberAccessExpressionSyntax memberAccess:
                return memberAccess.Expression;

            case MemberBindingExpressionSyntax binding:
                return binding.Ancestors()
                    .OfType<ConditionalAccessExpressionSyntax>()
                    .FirstOrDefault()?
                    .Expression;

            default:
                return null;
        }
    }

    private static async Task<Document> ApplyConcreteTypeAsync(
        Document document,
        TypeSyntax typeSyntax,
        string concreteTypeName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var newType = SyntaxFactory.ParseTypeName(concreteTypeName)
            .WithTriviaFrom(typeSyntax);
        var newRoot = root.ReplaceNode(typeSyntax, newType);
        return document.WithSyntaxRoot(newRoot);
    }

    private static async Task<Document> ApplyTryCatchAsync(
        Document document,
        ExpressionStatementSyntax statement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var originalText = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        string sourceText = originalText.ToString();
        string lineEnding = sourceText.Contains("\r\n")
            ? "\r\n"
            : "\n";

        var line = originalText.Lines.GetLineFromPosition(statement.SpanStart);
        int column = statement.SpanStart - line.Start;
        string indentation = originalText.ToString(line.Span)[..column];

        string body = statement.WithoutTrivia()
            .ToFullString()
            .Replace("\r\n", "\n")
            .TrimEnd();
        string bodyIndentation = indentation + "    ";
        var bodyBuilder = new StringBuilder();
        string[] bodyLines = body.Split('\n');
        for (int i = 0; i < bodyLines.Length; i++)
        {
            if (i > 0)
            {
                bodyBuilder.Append(lineEnding);
            }

            bodyBuilder.Append(bodyIndentation);
            bodyBuilder.Append(bodyLines[i]);
        }

        string tryText = string.Join(
            lineEnding,
            "try",
            indentation + "{",
            bodyBuilder.ToString(),
            indentation + "}",
            indentation + "catch (global::Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)",
            indentation + "{",
            indentation + "}");

        var tryStatement = SyntaxFactory.ParseStatement(tryText)
            .WithLeadingTrivia(statement.GetLeadingTrivia())
            .WithTrailingTrivia(statement.GetTrailingTrivia());

        var newRoot = root.ReplaceNode(statement, tryStatement);
        return document.WithSyntaxRoot(newRoot);
    }

    private static bool IsInsideTryBlock(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is TryStatementSyntax tryStatement
                && tryStatement.Block.Span.Contains(node.Span))
            {
                return true;
            }
        }

        return false;
    }

    private readonly record struct ConcreteTypeReplacement(
        TypeSyntax TypeSyntax,
        string TypeName);
}

