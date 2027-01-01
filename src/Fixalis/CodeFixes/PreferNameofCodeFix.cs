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

/// <summary>
/// Replaces the constant member name passed to a <see cref="System.Type"/>
/// reflection lookup with a <see langword="nameof"/> expression naming that member
/// on the receiver's type.
/// <para>
/// The action is offered only when the receiver's type is known at the call site
/// and the member exists there and is accessible, so the rewrite can never
/// introduce a binding that does not compile. An unknown receiver stays silent:
/// the name may genuinely not be reachable from that position.
/// </para>
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PreferNameofCodeFix))]
public sealed class PreferNameofCodeFix
    : CodeFixProvider
{
    public const string Title = "Use 'nameof'";
    public const string EquivalenceKey = nameof(PreferNameofCodeFix);

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0031"];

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
            var invocation = root.FindNode(diagnostic.Location.SourceSpan)
                .FirstAncestorOrSelf<InvocationExpressionSyntax>();

            if (invocation is null
                || !TryCreateNameofExpression(
                    semanticModel,
                    invocation,
                    context.CancellationToken,
                    out _,
                    out _))
            {
                continue;
            }

            var invocationSpan = invocation.Span;
            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellationToken => UseNameofAsync(
                        context.Document,
                        invocationSpan,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Document> UseNameofAsync(
        Document document,
        TextSpan invocationSpan,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
        if (semanticModel is null)
        {
            return document;
        }

        var invocation = root.FindNode(invocationSpan)
            .FirstAncestorOrSelf<InvocationExpressionSyntax>();

        if (invocation is null
            || !TryCreateNameofExpression(
                semanticModel,
                invocation,
                cancellationToken,
                out var nameArgument,
                out var nameofExpression))
        {
            return document;
        }

        var newRoot = root.ReplaceNode(
            nameArgument,
            nameofExpression.WithTriviaFrom(nameArgument));

        return document.WithSyntaxRoot(newRoot);
    }

    private static bool TryCreateNameofExpression(
        SemanticModel semanticModel,
        InvocationExpressionSyntax invocation,
        CancellationToken cancellationToken,
        out ExpressionSyntax nameArgument,
        out ExpressionSyntax nameofExpression)
    {
        nameArgument = null!;
        nameofExpression = null!;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
        {
            return false;
        }

        if (invocation.ArgumentList.Arguments.Count < 1)
        {
            return false;
        }

        var firstArgument = invocation.ArgumentList.Arguments[0];
        if (firstArgument.Expression is not LiteralExpressionSyntax literal
            || !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return false;
        }

        string memberName = literal.Token.ValueText;
        if (string.IsNullOrEmpty(memberName))
        {
            return false;
        }

        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol
            is not IMethodSymbol targetMethod)
        {
            return false;
        }

        if (!TryGetReflectedMemberKind(targetMethod.Name, out var reflectedMemberKind))
        {
            return false;
        }

        var reflectedType = ResolveReflectedType(
            semanticModel,
            memberAccess.Expression,
            cancellationToken);

        if (reflectedType is null
            || reflectedType.IsUnboundGenericType
            || reflectedType.TypeKind is TypeKind.Error)
        {
            return false;
        }

        int position = invocation.SpanStart;
        if (!semanticModel.IsAccessible(position, reflectedType))
        {
            return false;
        }

        if (!HasAccessibleMember(
            semanticModel,
            reflectedType,
            memberName,
            reflectedMemberKind,
            position))
        {
            return false;
        }

        // The minimal display name is the shortest spelling that binds at this
        // position, so the generated nameof always refers to the same type.
        string typeName = reflectedType.ToMinimalDisplayString(semanticModel, position);
        if (string.IsNullOrEmpty(typeName))
        {
            return false;
        }

        var memberAccessExpression = SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            SyntaxFactory.ParseTypeName(typeName),
            SyntaxFactory.IdentifierName(memberName));

        nameArgument = firstArgument.Expression;
        nameofExpression = SyntaxFactory.InvocationExpression(
            SyntaxFactory.IdentifierName("nameof"),
            SyntaxFactory.ArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument(memberAccessExpression))));

        return true;
    }

    private static INamedTypeSymbol? ResolveReflectedType(
        SemanticModel semanticModel,
        ExpressionSyntax receiver,
        CancellationToken cancellationToken)
    {
        if (receiver is TypeOfExpressionSyntax typeOfExpression)
        {
            return semanticModel.GetTypeInfo(
                typeOfExpression.Type,
                cancellationToken).Type as INamedTypeSymbol;
        }

        // An instance's runtime type is only known from its static type when that
        // type cannot be derived from, so GetType() is the only instance receiver
        // whose type the call site definitely sees.
        if (receiver is InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax getTypeAccess,
                ArgumentList.Arguments.Count: 0,
            }
            && getTypeAccess.Name.Identifier.ValueText is "GetType")
        {
            if (semanticModel.GetSymbolInfo(receiver, cancellationToken).Symbol
                is not IMethodSymbol { Name: "GetType", Parameters.Length: 0 } getTypeMethod
                || !IsObjectGetType(getTypeMethod))
            {
                return null;
            }

            if (semanticModel.GetTypeInfo(
                getTypeAccess.Expression,
                cancellationToken).Type is not INamedTypeSymbol operandType)
            {
                return null;
            }

            return operandType.IsSealed
                ? operandType
                : null;
        }

        return null;
    }

    private static bool IsObjectGetType(IMethodSymbol method)
    {
        for (var current = method; current is not null; current = current.OverriddenMethod)
        {
            if (current.ContainingType?.SpecialType is SpecialType.System_Object
                && current.Name is "GetType"
                && current.Parameters.Length is 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAccessibleMember(
        SemanticModel semanticModel,
        INamedTypeSymbol reflectedType,
        string memberName,
        ReflectedMemberKind reflectedMemberKind,
        int position)
    {
        // The reflection lookups walk base types, so the named member may be
        // declared anywhere in the hierarchy.
        for (var currentType = reflectedType;
            currentType is not null;
            currentType = currentType.BaseType)
        {
            foreach (var member in currentType.GetMembers(memberName))
            {
                if (!MatchesKind(member, reflectedMemberKind))
                {
                    continue;
                }

                if (semanticModel.IsAccessible(position, member))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool MatchesKind(ISymbol member, ReflectedMemberKind reflectedMemberKind)
    {
        return reflectedMemberKind switch
        {
            ReflectedMemberKind.Method => member is IMethodSymbol,
            ReflectedMemberKind.Property => member is IPropertySymbol,
            ReflectedMemberKind.Field => member is IFieldSymbol,
            ReflectedMemberKind.Event => member is IEventSymbol,
            _ => false,
        };
    }

    private static bool TryGetReflectedMemberKind(
        string lookupMethodName,
        out ReflectedMemberKind reflectedMemberKind)
    {
        reflectedMemberKind = lookupMethodName switch
        {
            "GetMethod" => ReflectedMemberKind.Method,
            "GetProperty" => ReflectedMemberKind.Property,
            "GetField" => ReflectedMemberKind.Field,
            "GetEvent" => ReflectedMemberKind.Event,
            _ => ReflectedMemberKind.None,
        };

        return reflectedMemberKind is not ReflectedMemberKind.None;
    }

    private enum ReflectedMemberKind
    {
        None,
        Method,
        Property,
        Field,
        Event,
    }
}

