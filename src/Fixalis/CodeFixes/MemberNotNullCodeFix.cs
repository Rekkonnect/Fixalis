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

// CS8618 says a non-nullable member is not assigned when a constructor exits,
// even though the constructor calls a method that does assign it. This fix
// annotates exactly those assigning methods with
// [MemberNotNull(nameof(member))], which is the documented way to tell the
// compiler about the postcondition. It never annotates a constructor and never
// fires when no called method assigns the member unconditionally with a
// non-null value, so an uninitialized member keeps its warning.
//
// The annotation and the member must live in the same document; a method in
// another document is left alone because this fix ships as a public,
// document-local fix.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MemberNotNullCodeFix))]
public sealed class MemberNotNullCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(MemberNotNullCodeFix);

    public const string TitleFormat = "Add [MemberNotNull(nameof({0}))] to {1}";

    private const string MemberNotNullAttributeName = "MemberNotNull";
    private const string MemberNotNullAttributeMetadataName
        = "System.Diagnostics.CodeAnalysis.MemberNotNullAttribute";
    private const string MemberNotNullNamespace = "System.Diagnostics.CodeAnalysis";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["CS8618"];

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
            var member = ResolveMember(
                diagnostic,
                root,
                semanticModel,
                context.CancellationToken);

            if (member is null)
            {
                continue;
            }

            var assigningMethods = FindAssigningMethods(
                member,
                root,
                semanticModel,
                context.CancellationToken);

            foreach (var method in assigningMethods)
            {
                string title = string.Format(
                    CultureInfo.InvariantCulture,
                    TitleFormat,
                    method.MemberName,
                    method.MethodName);

                context.RegisterCodeFix(
                    CodeAction.Create(
                        title,
                        cancellationToken => ApplyAsync(
                            context.Document,
                            method.DeclarationSpan,
                            method.MemberName,
                            cancellationToken),
                        EquivalenceKey),
                    diagnostic);
            }
        }
    }

    private static ISymbol? ResolveMember(
        Diagnostic diagnostic,
        SyntaxNode root,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        // CS8618 is reported on the constructor when one exists, and on the
        // member otherwise. The member is the declaration this fix annotates
        // for, so look at both locations.
        foreach (var location in diagnostic.AdditionalLocations.Prepend(diagnostic.Location))
        {
            var node = root.FindNode(location.SourceSpan, getInnermostNodeForTie: true);

            for (var current = node; current is not null; current = current.Parent)
            {
                var symbol = semanticModel.GetDeclaredSymbol(current, cancellationToken);
                if (symbol is IFieldSymbol or IPropertySymbol)
                {
                    return symbol;
                }
            }
        }

        return null;
    }

    private static IReadOnlyList<AssigningMethod> FindAssigningMethods(
        ISymbol member,
        SyntaxNode root,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (member.IsStatic || member.ContainingType is null)
        {
            return [];
        }

        var containingType = member.ContainingType;
        var result = new List<AssigningMethod>();
        var seen = new HashSet<SyntaxNode>();

        foreach (var constructor in containingType.InstanceConstructors)
        {
            if (constructor.IsStatic)
            {
                continue;
            }

            var constructorSyntax = constructor.DeclaringSyntaxReferences
                .FirstOrDefault(reference => reference.SyntaxTree == root.SyntaxTree)
                ?.GetSyntax(cancellationToken) as ConstructorDeclarationSyntax;

            if (constructorSyntax?.Body is null)
            {
                continue;
            }

            foreach (var statement in constructorSyntax.Body.Statements)
            {
                if (statement is not ExpressionStatementSyntax
                    {
                        Expression: InvocationExpressionSyntax invocation,
                    })
                {
                    continue;
                }

                if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol
                    is not IMethodSymbol called)
                {
                    continue;
                }

                if (called.MethodKind is not MethodKind.Ordinary
                    || !SymbolEqualityComparer.Default.Equals(called.ContainingType, containingType))
                {
                    continue;
                }

                var declaration = called.DeclaringSyntaxReferences
                    .FirstOrDefault(reference => reference.SyntaxTree == root.SyntaxTree)
                    ?.GetSyntax(cancellationToken) as MethodDeclarationSyntax;

                if (declaration?.Body is null || !seen.Add(declaration))
                {
                    continue;
                }

                if (!AssignsMemberUnconditionally(
                    declaration,
                    member,
                    semanticModel,
                    cancellationToken))
                {
                    continue;
                }

                if (HasMemberNotNull(called, member.Name))
                {
                    continue;
                }

                result.Add(new AssigningMethod(declaration.Span, called.Name, member.Name));
            }
        }

        return result;
    }

    private static bool AssignsMemberUnconditionally(
        MethodDeclarationSyntax method,
        ISymbol member,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        bool assignedSafely = false;

        foreach (var statement in method.Body!.Statements)
        {
            if (statement is ExpressionStatementSyntax
                {
                    Expression: AssignmentExpressionSyntax assignment,
                }
                && TargetsMember(assignment.Left, member, semanticModel, cancellationToken))
            {
                if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
                {
                    // A compound or coalesce assignment can leave the member
                    // unchanged or produce a value outside this postcondition.
                    return false;
                }

                if (ContainsMemberWrite(
                    assignment.Right,
                    member,
                    semanticModel,
                    cancellationToken))
                {
                    // A nested write to the same member makes the final value
                    // depend on evaluation order this analysis does not model.
                    return false;
                }

                assignedSafely = IsUnconditionallyNonNull(
                    assignment.Right,
                    semanticModel,
                    cancellationToken);
                continue;
            }

            if (ContainsMemberWrite(statement, member, semanticModel, cancellationToken))
            {
                // A conditional, nested, compound or by-reference write can
                // change the member on a path this analysis cannot prove.
                return false;
            }

            if (!assignedSafely && HasDirectReturn(statement))
            {
                // The method can exit before a later assignment establishes the
                // postcondition.
                return false;
            }
        }

        return assignedSafely;
    }

    private static bool IsUnconditionallyNonNull(
        ExpressionSyntax value,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        // A null-forgiving operator asserts non-nullness without guaranteeing
        // it at runtime, so the annotation would be a lie.
        if (value.DescendantNodesAndSelf().Any(static node =>
            node.IsKind(SyntaxKind.SuppressNullableWarningExpression)))
        {
            return false;
        }

        if (value is LiteralExpressionSyntax literal
            && (literal.IsKind(SyntaxKind.NullLiteralExpression)
                || literal.IsKind(SyntaxKind.DefaultLiteralExpression)))
        {
            return false;
        }

        if (value is DefaultExpressionSyntax)
        {
            return false;
        }

        var nullability = semanticModel.GetTypeInfo(value, cancellationToken).Nullability;
        return nullability.FlowState is NullableFlowState.NotNull;
    }

    private static bool HasDirectReturn(StatementSyntax statement)
    {
        return statement.DescendantNodesAndSelf().OfType<ReturnStatementSyntax>().Any();
    }

    private static bool ContainsMemberWrite(
        SyntaxNode root,
        ISymbol member,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var node in root.DescendantNodesAndSelf())
        {
            switch (node)
            {
                case AssignmentExpressionSyntax assignment
                    when TargetsMember(
                        assignment.Left,
                        member,
                        semanticModel,
                        cancellationToken):
                    return true;

                case PrefixUnaryExpressionSyntax prefix
                    when (prefix.IsKind(SyntaxKind.PreIncrementExpression)
                        || prefix.IsKind(SyntaxKind.PreDecrementExpression))
                    && TargetsMember(
                        prefix.Operand,
                        member,
                        semanticModel,
                        cancellationToken):
                    return true;

                case PostfixUnaryExpressionSyntax postfix
                    when (postfix.IsKind(SyntaxKind.PostIncrementExpression)
                        || postfix.IsKind(SyntaxKind.PostDecrementExpression))
                    && TargetsMember(
                        postfix.Operand,
                        member,
                        semanticModel,
                        cancellationToken):
                    return true;

                case ArgumentSyntax argument
                    when (argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)
                        || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword))
                    && TargetsMember(
                        argument.Expression,
                        member,
                        semanticModel,
                        cancellationToken):
                    return true;
            }
        }

        return false;
    }

    private static bool TargetsMember(
        ExpressionSyntax expression,
        ISymbol member,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (SymbolEqualityComparer.Default.Equals(
            semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol,
            member))
        {
            return true;
        }

        foreach (var identifier in expression.DescendantNodesAndSelf()
            .OfType<IdentifierNameSyntax>())
        {
            if (SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol,
                member))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasMemberNotNull(IMethodSymbol method, string memberName)
    {
        foreach (var attribute in method.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() != MemberNotNullAttributeMetadataName)
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length == 1
                && attribute.ConstructorArguments[0].Value as string == memberName)
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        TextSpan declarationSpan,
        string memberName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var method = root
            .FindNode(declarationSpan, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<MethodDeclarationSyntax>();

        if (method is null)
        {
            return document;
        }

        string newLine = root.ToFullString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";

        var attributeList = SyntaxFactory.AttributeList(
            SyntaxFactory.SingletonSeparatedList(
                SyntaxFactory.Attribute(
                    SyntaxFactory.IdentifierName(MemberNotNullAttributeName),
                    SyntaxFactory.AttributeArgumentList(
                        SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.AttributeArgument(
                                SyntaxFactory.InvocationExpression(
                                    SyntaxFactory.IdentifierName("nameof"),
                                    SyntaxFactory.ArgumentList(
                                        SyntaxFactory.SingletonSeparatedList(
                                            SyntaxFactory.Argument(
                                                SyntaxFactory.IdentifierName(memberName)))))))))));

        string indentation = GetLineIndentation(
            method.GetLeadingTrivia().ToFullString());

        var lineBreak = SyntaxFactory.EndOfLine(newLine);

        MethodDeclarationSyntax annotated;
        if (method.AttributeLists.Count == 0)
        {
            // The indentation and the separating blank line belong to the first
            // token, which becomes the attribute list once it is inserted.
            var originalLeadingTrivia = method.GetLeadingTrivia();

            annotated = method
                .WithLeadingTrivia()
                .WithAttributeLists(
                    method.AttributeLists.Add(
                        attributeList
                            .WithLeadingTrivia(originalLeadingTrivia)
                            .WithTrailingTrivia(
                                SyntaxFactory.TriviaList(
                                    lineBreak,
                                    SyntaxFactory.Whitespace(indentation)))));
        }
        else
        {
            // Existing attributes keep their own leading trivia and comments.
            // Insert the new attribute after them on its own line, preserving
            // the indentation already attached to the method's first token.
            var lastAttributeList = method.AttributeLists[^1];
            var lastTrailingTrivia = lastAttributeList.GetLastToken().TrailingTrivia;
            bool previousEndsWithLineBreak = lastTrailingTrivia.Count > 0
                && lastTrailingTrivia[^1].IsKind(SyntaxKind.EndOfLineTrivia);

            var newLeadingTrivia = previousEndsWithLineBreak
                ? SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(indentation))
                : SyntaxFactory.TriviaList(
                    lineBreak,
                    SyntaxFactory.Whitespace(indentation));

            var firstToken = GetFirstTokenAfterAttributes(method);
            bool methodStartsOnOwnLine = firstToken.LeadingTrivia.Count > 0
                && firstToken.LeadingTrivia[0].IsKind(SyntaxKind.WhitespaceTrivia);

            var newTrailingTrivia = methodStartsOnOwnLine
                ? SyntaxFactory.TriviaList(lineBreak)
                : SyntaxFactory.TriviaList(
                    lineBreak,
                    SyntaxFactory.Whitespace(indentation));

            annotated = method.WithAttributeLists(
                method.AttributeLists.Add(
                    attributeList
                        .WithLeadingTrivia(newLeadingTrivia)
                        .WithTrailingTrivia(newTrailingTrivia)));
        }

        var newRoot = root.ReplaceNode(method, annotated);
        newRoot = EnsureUsingDirective((CompilationUnitSyntax)newRoot, newLine);

        return document.WithSyntaxRoot(newRoot);
    }

    private static SyntaxToken GetFirstTokenAfterAttributes(MethodDeclarationSyntax method)
    {
        return method.Modifiers.Count > 0
            ? method.Modifiers[0]
            : method.ReturnType.GetFirstToken();
    }

    private static CompilationUnitSyntax EnsureUsingDirective(
        CompilationUnitSyntax root,
        string newLine)
    {
        foreach (var directive in root.Usings)
        {
            if (directive.Name?.ToFullString().Trim() == MemberNotNullNamespace)
            {
                return root;
            }
        }

        var newDirective = SyntaxFactory.UsingDirective(
                SyntaxFactory.ParseName(MemberNotNullNamespace))
            .WithTrailingTrivia(
                root.Usings.Count > 0
                    ? SyntaxFactory.TriviaList(
                        SyntaxFactory.EndOfLine(newLine))
                    : SyntaxFactory.TriviaList(
                        SyntaxFactory.EndOfLine(newLine),
                        SyntaxFactory.EndOfLine(newLine)));

        if (root.Usings.Count == 0)
        {
            return root.WithUsings(SyntaxFactory.SingletonList(newDirective));
        }

        return root.WithUsings(root.Usings.Add(newDirective));
    }

    private static string GetLineIndentation(string triviaText)
    {
        int lastNewLine = triviaText.LastIndexOf('\n');
        string line = lastNewLine >= 0 ? triviaText[(lastNewLine + 1)..] : triviaText;

        return line.All(char.IsWhiteSpace) ? line : string.Empty;
    }

    private readonly record struct AssigningMethod(
        TextSpan DeclarationSpan,
        string MethodName,
        string MemberName);
}

