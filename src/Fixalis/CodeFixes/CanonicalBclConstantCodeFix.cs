// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

/// <summary>
/// Replaces constructor and factory calls that produce a well-known default
/// value with the canonical BCL member.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CanonicalBclConstantCodeFix))]
public sealed class CanonicalBclConstantCodeFix
    : CodeFixProvider
{
    public const string GuidTitle = "Use Guid.Empty";
    public const string TimeSpanTitle = "Use TimeSpan.Zero";
    public const string DateTimeTitle = "Use DateTime.UnixEpoch";
    public const string ArrayTitle = "Use Array.Empty<T>()";

    public const string GuidEquivalenceKey = "GuidEmpty";
    public const string TimeSpanEquivalenceKey = "TimeSpanZero";
    public const string DateTimeEquivalenceKey = "DateTimeUnixEpoch";
    public const string ArrayEquivalenceKey = "ArrayEmpty";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0061", "FXL0116", "FXL0117", "FXL0118"];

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
            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var target = FindTargetNode(node);
            if (target is null)
            {
                continue;
            }

            switch (target)
            {
                case ObjectCreationExpressionSyntax creation:
                    RegisterObjectCreation(context, diagnostic, semanticModel, creation);
                    break;

                case ImplicitObjectCreationExpressionSyntax implicitCreation:
                    RegisterImplicitObjectCreation(
                        context,
                        diagnostic,
                        semanticModel,
                        implicitCreation);
                    break;

                case InvocationExpressionSyntax invocation:
                    RegisterTimeSpan(context, diagnostic, semanticModel, invocation);
                    break;

                case ArrayCreationExpressionSyntax arrayCreation:
                    RegisterArray(context, diagnostic, arrayCreation);
                    break;
            }
        }
    }

    // The diagnostic marks the canonical value (the type name or the zero
    // argument), so climb to the expression the action replaces.
    private static SyntaxNode? FindTargetNode(SyntaxNode node)
    {
        return node.FirstAncestorOrSelf<SyntaxNode>(
            static current => current is ObjectCreationExpressionSyntax
                or ImplicitObjectCreationExpressionSyntax
                or InvocationExpressionSyntax
                or ArrayCreationExpressionSyntax);
    }

    private static void RegisterObjectCreation(
        CodeFixContext context,
        Diagnostic diagnostic,
        SemanticModel semanticModel,
        ObjectCreationExpressionSyntax creation)
    {
        var type = semanticModel.GetTypeInfo(creation, context.CancellationToken).Type!;

        string typeName = creation.Type?.ToString()
            ?? type.ToMinimalDisplayString(semanticModel, creation.SpanStart);

        if (type.ToDisplayString() == "System.Guid")
        {
            Register(
                context,
                diagnostic,
                GuidTitle,
                GuidEquivalenceKey,
                creation,
                typeName + ".Empty");
            return;
        }

        if (type.ToDisplayString() == "System.DateTime")
        {
            Register(
                context,
                diagnostic,
                DateTimeTitle,
                DateTimeEquivalenceKey,
                creation,
                typeName + ".UnixEpoch");
        }
    }

    private static void RegisterImplicitObjectCreation(
        CodeFixContext context,
        Diagnostic diagnostic,
        SemanticModel semanticModel,
        ImplicitObjectCreationExpressionSyntax creation)
    {
        var type = semanticModel.GetTypeInfo(creation, context.CancellationToken).Type!;

        string typeName = type.ToMinimalDisplayString(semanticModel, creation.SpanStart);

        if (type.ToDisplayString() == "System.Guid")
        {
            Register(
                context,
                diagnostic,
                GuidTitle,
                GuidEquivalenceKey,
                creation,
                typeName + ".Empty");
            return;
        }

        if (type.ToDisplayString() == "System.DateTime")
        {
            Register(
                context,
                diagnostic,
                DateTimeTitle,
                DateTimeEquivalenceKey,
                creation,
                typeName + ".UnixEpoch");
        }
    }

    private static void RegisterTimeSpan(
        CodeFixContext context,
        Diagnostic diagnostic,
        SemanticModel semanticModel,
        InvocationExpressionSyntax invocation)
    {
        var method = (IMethodSymbol)semanticModel
            .GetSymbolInfo(invocation, context.CancellationToken)
            .Symbol!;

        string receiver = invocation.Expression is MemberAccessExpressionSyntax memberAccess
            ? memberAccess.Expression.ToString()
            : method.ContainingType.ToMinimalDisplayString(semanticModel, invocation.SpanStart);

        Register(
            context,
            diagnostic,
            TimeSpanTitle,
            TimeSpanEquivalenceKey,
            invocation,
            receiver + ".Zero");
    }

    private static void RegisterArray(
        CodeFixContext context,
        Diagnostic diagnostic,
        ArrayCreationExpressionSyntax arrayCreation)
    {
        string elementType = arrayCreation.Type.ElementType.ToString();
        Register(
            context,
            diagnostic,
            ArrayTitle,
            ArrayEquivalenceKey,
            arrayCreation,
            $"Array.Empty<{elementType}>()");
    }

    private static void Register(
        CodeFixContext context,
        Diagnostic diagnostic,
        string title,
        string equivalenceKey,
        SyntaxNode node,
        string replacement)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken => ReplaceAsync(
                    context.Document,
                    node,
                    replacement,
                    cancellationToken),
                equivalenceKey),
            diagnostic);
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        SyntaxNode node,
        string replacementText,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var replacement = SyntaxFactory.ParseExpression(replacementText)
            .WithTriviaFrom(node);

        var newRoot = root.ReplaceNode(node, replacement);
        return document.WithSyntaxRoot(newRoot);
    }
}

