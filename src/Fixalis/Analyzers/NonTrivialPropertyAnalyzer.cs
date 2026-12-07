// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers.DiagnosticHelpers;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Collections.Immutable;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
public sealed class NonTrivialPropertyAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        RegisterNodeActions(context);
    }

    private void RegisterNodeActions(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeDeclaration,
            SyntaxKind.EventDeclaration,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.IndexerDeclaration);
    }

    private void AnalyzeDeclaration(
        SyntaxNodeAnalysisContext context)
    {
        var declaration = context.Node as BasePropertyDeclarationSyntax;
        if (declaration is null)
        {
            return;
        }

        var model = context.SemanticModel;

        foreach (var accessor in declaration.AccessorList?.Accessors ?? [])
        {
            AnalyzeStatements(context, model, GetStatements(accessor));
        }

        switch (declaration)
        {
            case PropertyDeclarationSyntax { ExpressionBody: { } propertyExpressionBody }:
                AnalyzeStatements(context, model, [propertyExpressionBody.Expression]);
                break;

            case IndexerDeclarationSyntax { ExpressionBody: { } indexerExpressionBody }:
                AnalyzeStatements(context, model, [indexerExpressionBody.Expression]);
                break;
        }
    }

    private static void AnalyzeStatements(
        SyntaxNodeAnalysisContext context,
        SemanticModel model,
        IEnumerable<SyntaxNode> statements)
    {
        // We do not report any diagnostics on enumerator-styled getters
        // since their non-trivial computation will be performed during the
        // enumeration of the returned value; the property itself is trivial
        // to compute (only initializes and returns an instance of the
        // enumerator)
        bool hasYieldReturn = HasYieldReturn(statements);
        if (hasYieldReturn)
        {
            return;
        }

        var operations = GetOperations(statements, model, context.CancellationToken);
        foreach (var operation in operations)
        {
            if (IsInsideAnonymous(operation))
            {
                continue;
            }

            bool isNonTrivial = IsNonTrivialInvocation(operation);
            if (isNonTrivial)
            {
                var location = GetAppropriateLocationForDiagnostic(operation.Syntax);
                ReportDiagnostic(
                    context,
                    DiagnosticsFactory.CreateFXL0003(location));
            }
        }
    }

    private static Location GetAppropriateLocationForDiagnostic(SyntaxNode syntax)
    {
        return syntax switch
        {
            InvocationExpressionSyntax invocation
                => NodeSpanHelpers.GetInvocationOnlyLocation(invocation),

            _ => GetAppropriateSyntaxForDiagnostic(syntax).GetLocation()!,
        };
    }

    private static SyntaxNodeOrToken GetAppropriateSyntaxForDiagnostic(SyntaxNode node)
    {
        return node switch
        {
            ForEachStatementSyntax loop => loop.ForEachKeyword,
            ForStatementSyntax loop => loop.ForKeyword,
            WhileStatementSyntax loop => loop.WhileKeyword,
            DoStatementSyntax loop => loop.DoKeyword,
            GotoStatementSyntax @goto => @goto.GotoKeyword,

            _ => node,
        };
    }

    private static IEnumerable<SyntaxNode> GetStatements(
        AccessorDeclarationSyntax accessor)
    {
        if (accessor.ExpressionBody is not null)
        {
            return [accessor.ExpressionBody.Expression];
        }

        return accessor.Body?.Statements ?? [];
    }

    private static IEnumerable<IOperation> GetOperations(
        IEnumerable<SyntaxNode> nodes,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        foreach (var node in nodes)
        {
            var operation = model.GetOperation(node, cancellationToken);
            if (operation is null)
                continue;

            foreach (var descendant in operation.DescendantsAndSelf())
            {
                yield return descendant;
            }
        }
    }

    private static bool IsInsideAnonymous(IOperation operation)
    {
        return HasAncestor<IAnonymousFunctionOperation>(operation);
    }

    private static bool HasAncestor<TOperation>(IOperation operation)
        where TOperation : IOperation
    {
        return Ancestors(operation).OfType<TOperation>().Any();
    }

    private static IEnumerable<IOperation> Ancestors(IOperation operation)
    {
        var current = operation.Parent;
        while (current is not null)
        {
            yield return current;
            current = current.Parent;
        }
    }

    private static bool IsNonTrivialInvocation(IOperation operation)
    {
        switch (operation.Kind)
        {
            case OperationKind.Loop:
            {
                // Any loop is a non-constant-time computation
                return true;
            }
            case OperationKind.Branch
            when operation is IBranchOperation branch
                && branch.BranchKind is BranchKind.GoTo:
            {
                // Any goto is a potential threat
                return true;
            }
            case OperationKind.Invocation:
            {
                var invocation = (IInvocationOperation)operation;
                if (IsKnownTrivialMethod(invocation.TargetMethod))
                {
                    return false;
                }
                return IsNonTrivialInvocation(
                    invocation.Arguments, invocation.TargetMethod.ReturnType, invocation);
            }
            case OperationKind.DynamicInvocation:
            {
                // Any dynamic invocation is a potential threat; never trust it
                return true;
            }
            case OperationKind.FunctionPointerInvocation:
            {
                var invocation = (IFunctionPointerInvocationOperation)operation;
                return IsNonTrivialInvocation(
                    invocation.Arguments, invocation.Type, invocation);
            }
        }

        return false;
    }

    private static bool IsNonTrivialInvocation(
        ImmutableArray<IArgumentOperation> arguments,
        ITypeSymbol? returnType,
        IOperation operation)
    {
        // Non-scalar types are usually used in non-trivial computations,
        // best to avoid using them inside property bodies
        if (KnownSpecialSymbols.IsNonScalarType(returnType))
        {
            return true;
        }

        // Also invoking methods involving them is prone to non-constant-time
        // computations
        if (HasNonScalarType(arguments))
        {
            return true;
        }

        // Invoking methods with by-ref arguments to either locals or fields
        // is probably okay? TODO: Evaluate
        if (HasRefArgument(arguments))
        {
            return false;
        }

        // Void methods always work with state
        if (returnType?.SpecialType is SpecialType.System_Void)
        {
            return true;
        }

        // No arguments implies that the method is either relying on loaded state,
        // loading state from an external source, or generating state that is
        // then used, which is usually non-trivial work
        if (arguments.Length is 0)
        {
            return true;
        }

        // Ignoring the result of any kind implies the non-triviality of introducing
        // side effects, which should always be represented by a method
        if (operation.Parent?.Kind is OperationKind.ExpressionStatement)
        {
            return true;
        }

        return false;
    }

    private static bool IsKnownTrivialMethod(IMethodSymbol method)
    {
        if (KnownSpecialSymbols.IsTypeGetTypeCode(method))
        {
            return true;
        }

        return method
            is
            {
                ContainingType.SpecialType: SpecialType.System_Object,
                Name: nameof(object.GetType)
                    or nameof(object.ReferenceEquals)
            }
            ;
    }

    private static bool HasRefArgument(ImmutableArray<IArgumentOperation> arguments)
    {
        foreach (var argument in arguments)
        {
            if (argument.Parameter?.RefKind is not RefKind.None)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasNonScalarType(ImmutableArray<IArgumentOperation> arguments)
    {
        return arguments
            .Any(static s => KnownSpecialSymbols.IsNonScalarType(s.Parameter?.Type));
    }

    private static bool HasYieldReturn(IEnumerable<SyntaxNode> statements)
    {
        return statements
            .SelectMany(s => s.DescendantNodesAndSelf())
            .Any(s => s.IsKind(SyntaxKind.YieldReturnStatement));
    }
}

