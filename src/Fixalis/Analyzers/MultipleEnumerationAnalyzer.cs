// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MultipleEnumerationAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.ConstructorDeclaration);
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context)
    {
        var (parameters, body) = GetDeclarationParts(context.Node);
        if (body is null)
        {
            return;
        }

        var semanticModel = context.SemanticModel;
        var cancellationToken = context.CancellationToken;
        var candidates = new List<ISymbol>();

        foreach (var parameter in parameters)
        {
            var parameterSymbol = semanticModel.GetDeclaredSymbol(parameter, cancellationToken)
                as IParameterSymbol;
            if (parameterSymbol is not null && IsEnumerableType(parameterSymbol.Type))
            {
                candidates.Add(parameterSymbol);
            }
        }

        foreach (var declarator in body.DescendantNodesAndSelf(ShouldDescendInto)
            .OfType<VariableDeclaratorSyntax>())
        {
            var localSymbol = semanticModel.GetDeclaredSymbol(declarator, cancellationToken)
                as ILocalSymbol;
            if (localSymbol is not null && IsEnumerableType(localSymbol.Type))
            {
                candidates.Add(localSymbol);
            }
        }

        foreach (var candidate in candidates)
        {
            if (CountEnumerations(body, candidate, semanticModel, cancellationToken) > 1)
            {
                Report(context, candidate);
            }
        }
    }

    private static (IReadOnlyList<ParameterSyntax> Parameters, SyntaxNode? Body) GetDeclarationParts(
        SyntaxNode declaration)
    {
        if (declaration is MethodDeclarationSyntax method)
        {
            return (method.ParameterList.Parameters,
                (SyntaxNode?)method.Body ?? method.ExpressionBody);
        }

        if (declaration is LocalFunctionStatementSyntax localFunction)
        {
            return (localFunction.ParameterList.Parameters,
                (SyntaxNode?)localFunction.Body ?? localFunction.ExpressionBody);
        }

        var constructor = (ConstructorDeclarationSyntax)declaration;
        return (constructor.ParameterList.Parameters,
            (SyntaxNode?)constructor.Body ?? constructor.ExpressionBody);
    }

    private static bool ShouldDescendInto(SyntaxNode node)
    {
        // Nested functions have their own declaration and their own scope; the
        // enclosing body must not attribute their references to outer locals.
        return node is not LocalFunctionStatementSyntax
            && node is not AnonymousFunctionExpressionSyntax;
    }

    private static bool IsEnumerableType(ITypeSymbol type)
    {
        // Only the enumerable interfaces replay an unknown source. Strings,
        // arrays, List<T> and other materialized collections are safe.
        var definition = type.OriginalDefinition;

        if (definition.SpecialType == SpecialType.System_Collections_IEnumerable)
        {
            return true;
        }

        return definition.TypeKind == TypeKind.Interface
            && definition.SpecialType
                == SpecialType.System_Collections_Generic_IEnumerable_T;
    }

    private static int CountEnumerations(
        SyntaxNode body,
        ISymbol symbol,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        int count = 0;

        foreach (var identifier in body.DescendantNodesAndSelf(ShouldDescendInto)
            .OfType<IdentifierNameSyntax>())
        {
            var referencedSymbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
            if (!SymbolEqualityComparer.Default.Equals(referencedSymbol, symbol))
            {
                continue;
            }

            if (IsEnumerationReference(identifier, semanticModel, cancellationToken))
            {
                count++;
                if (count > 1)
                {
                    return count;
                }
            }
        }

        return count;
    }

    private static bool IsEnumerationReference(
        IdentifierNameSyntax identifier,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var parent = identifier.Parent;

        if (parent is ForEachStatementSyntax forEachStatement
            && forEachStatement.Expression == identifier)
        {
            return true;
        }

        if (parent is FromClauseSyntax fromClause
            && fromClause.Expression == identifier)
        {
            return true;
        }

        // Enumerable.Count(items) and other static LINQ entry points.
        if (parent is ArgumentSyntax
            {
                Parent: ArgumentListSyntax
                {
                    Parent: InvocationExpressionSyntax staticInvocation,
                },
            }
            && IsLinqInvocation(staticInvocation, semanticModel, cancellationToken))
        {
            return true;
        }

        // items.Count(), items.Where(...), items.GetEnumerator() and other
        // instance or extension method calls on the enumerable itself.
        if (parent is MemberAccessExpressionSyntax memberAccess
            && memberAccess.Expression == identifier
            && memberAccess.Parent is InvocationExpressionSyntax invocation)
        {
            return IsEnumerationInvocation(invocation, semanticModel, cancellationToken);
        }

        return false;
    }

    private static bool IsEnumerationInvocation(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var method = semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol as IMethodSymbol;
        return method is not null
            && (method.Name == "GetEnumerator" || IsLinqMethod(method));
    }

    private static bool IsLinqInvocation(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var method = semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol as IMethodSymbol;
        return method is not null && IsLinqMethod(method);
    }

    private static bool IsLinqMethod(IMethodSymbol method)
    {
        return method.ContainingType?.ToDisplayString()
            is "System.Linq.Enumerable" or "System.Linq.Queryable";
    }

    private static void Report(SyntaxNodeAnalysisContext context, ISymbol symbol)
    {
        var location = symbol.Locations.FirstOrDefault();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0071(location));
        }
    }
}

