// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Analyzers;

/// <summary>
/// Shared syntax and symbol lookups for the local function capture rules. Both
/// rules work inside one method body: they resolve a local function's calls, its
/// reads and the writes to the symbols it could capture.
/// </summary>
internal static class LocalFunctionSymbols
{
    public static IEnumerable<LocalFunctionStatementSyntax> GetLocalFunctions(
        MethodDeclarationSyntax method)
    {
        return method.Body?.DescendantNodes().OfType<LocalFunctionStatementSyntax>()
            ?? [];
    }

    /// <summary>
    /// Every reference to the local function inside the method body, calls and
    /// method group conversions alike. A rule that rewrites a signature has to
    /// treat any reference it cannot rewrite as a refusal, so the reference list
    /// is the unit of decision rather than the call list.
    /// </summary>
    public static IReadOnlyList<IdentifierNameSyntax> FindReferences(
        MethodDeclarationSyntax method,
        LocalFunctionStatementSyntax localFunction,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        string name = localFunction.Identifier.ValueText;
        var references = new List<IdentifierNameSyntax>();

        foreach (var identifier in method.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (identifier.Identifier.ValueText != name)
            {
                continue;
            }

            if (semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol
                is not IMethodSymbol { MethodKind: MethodKind.LocalFunction } target)
            {
                continue;
            }

            if (!IsSameDeclaration(target, localFunction))
            {
                continue;
            }

            references.Add(identifier);
        }

        return references;
    }

    public static bool IsSameDeclaration(
        IMethodSymbol method,
        LocalFunctionStatementSyntax localFunction)
    {
        return method.DeclaringSyntaxReferences
            .Any(reference => reference.Span == localFunction.Span);
    }

    /// <summary>
    /// True when the symbol is read through <c>nameof</c>, which does not
    /// capture a value.
    /// </summary>
    public static bool IsInsideNameOf(SyntaxNode node, SyntaxNode boundary)
    {
        for (SyntaxNode? current = node; current is not null && current != boundary; current = current.Parent)
        {
            if (current is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when anything in <paramref name="scope"/> writes the symbol: an
    /// assignment, an increment, or a ref/out/in argument. A captured read is
    /// only equivalent while the symbol keeps the value it had at the call site,
    /// so any write makes the capture rule stay silent.
    /// </summary>
    public static bool IsWritten(
        ISymbol symbol,
        SyntaxNode scope,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var node in scope.DescendantNodes())
        {
            switch (node)
            {
                case AssignmentExpressionSyntax assignment
                    when BindsTo(assignment.Left, symbol, semanticModel, cancellationToken):
                case PrefixUnaryExpressionSyntax prefix
                    when prefix.IsKind(SyntaxKind.PreIncrementExpression)
                    || prefix.IsKind(SyntaxKind.PreDecrementExpression):
                case PostfixUnaryExpressionSyntax postfix
                    when postfix.IsKind(SyntaxKind.PostIncrementExpression)
                    || postfix.IsKind(SyntaxKind.PostDecrementExpression):
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when the local function declares a name that a removed parameter
    /// would otherwise bind to, which makes the capture unsafe to spell. The
    /// parameter being removed is excluded, and so is the local function's own
    /// identifier: neither can shadow the captured symbol.
    /// </summary>
    public static bool DeclaresName(
        LocalFunctionStatementSyntax localFunction,
        ParameterSyntax removedParameter,
        string name)
    {
        foreach (var parameter in localFunction.ParameterList.Parameters)
        {
            if (parameter != removedParameter
                && parameter.Identifier.ValueText == name)
            {
                return true;
            }
        }

        if (localFunction.Body is null)
        {
            return false;
        }

        foreach (var node in localFunction.Body.DescendantNodes())
        {
            switch (node)
            {
                case SingleVariableDesignationSyntax designation
                    when designation.Identifier.ValueText == name:
                case VariableDeclaratorSyntax variable
                    when variable.Identifier.ValueText == name:
                case ParameterSyntax parameter
                    when parameter.Identifier.ValueText == name:
                case LocalFunctionStatementSyntax nested
                    when nested.Identifier.ValueText == name:
                    return true;
            }
        }

        return false;
    }

    private static bool BindsTo(
        ExpressionSyntax expression,
        ISymbol symbol,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        return semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol is { } bound
            && SymbolEqualityComparer.Default.Equals(bound, symbol);
    }
}

