// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports an awaitable-typed local, or a local holding a sequence of awaitables,
/// whose value is never awaited, returned, passed to another call, or read
/// through an observing member (<c>Result</c>, <c>Wait</c>, <c>GetAwaiter</c>).
/// Awaitability comes from <see cref="AwaitableTypeHelpers"/>, so a ValueTask and
/// a custom awaitable count like a Task. A local that only has its
/// <c>Status</c> or <c>IsCompleted</c> read looks like it waits for the work
/// while nothing observes its completion or failure.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class UnobservedTaskResultAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeLocalDeclaration,
            SyntaxKind.LocalDeclarationStatement);
    }

    private static void AnalyzeLocalDeclaration(SyntaxNodeAnalysisContext context)
    {
        var declaration = (LocalDeclarationStatementSyntax)context.Node;
        var model = context.SemanticModel;
        var root = declaration.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (var declarator in declaration.Declaration.Variables)
        {
            if (declarator.Initializer is null)
            {
                continue;
            }

            if (model.GetDeclaredSymbol(declarator, context.CancellationToken)
                is not ILocalSymbol local)
            {
                continue;
            }

            if (!IsAwaitable(local.Type) && !IsAwaitableCollection(local.Type))
            {
                continue;
            }

            var references = root.DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Where(identifier => SymbolEqualityComparer.Default.Equals(
                    model.GetSymbolInfo(identifier, context.CancellationToken).Symbol,
                    local))
                .ToArray();

            if (references.Any(IsObserved))
            {
                continue;
            }

            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0107(
                    declarator.Identifier.GetLocation(),
                    local.Name));
        }
    }

    private static bool IsObserved(IdentifierNameSyntax reference)
    {
        if (reference.Parent is MemberAccessExpressionSyntax access
            && access.Expression == reference
            && access.Name.Identifier.ValueText is "Result" or "Wait" or "GetAwaiter" or "GetResult")
        {
            return true;
        }

        var top = (ExpressionSyntax)reference;

        while (top.Parent is MemberAccessExpressionSyntax memberAccess
            && memberAccess.Expression == top)
        {
            top = memberAccess;
        }

        // A member read such as 'task.Status' is not the task being observed.
        if (top != reference)
        {
            return false;
        }

        return top.Parent
            is AwaitExpressionSyntax
            or ReturnStatementSyntax
            or ArgumentSyntax
            or AssignmentExpressionSyntax;
    }

    private static bool IsAwaitable(ITypeSymbol type)
    {
        return type is INamedTypeSymbol named
            && AwaitableTypeHelpers.GetAwaitableTypeInfo(named) is not null;
    }

    private static bool IsAwaitableCollection(ITypeSymbol type)
    {
        var elementType = GetElementType(type);
        return elementType is not null && IsAwaitable(elementType);
    }

    private static ITypeSymbol? GetElementType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return array.ElementType;
        }

        if (type is not INamedTypeSymbol named)
        {
            return null;
        }

        if (IsEnumerable(named.OriginalDefinition))
        {
            return named.TypeArguments[0];
        }

        foreach (var @interface in named.AllInterfaces)
        {
            if (IsEnumerable(@interface.OriginalDefinition))
            {
                return @interface.TypeArguments[0];
            }
        }

        return null;
    }

    private static bool IsEnumerable(INamedTypeSymbol type)
    {
        return type.Name == "IEnumerable"
            && type.Arity is 1
            && type.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic";
    }
}

