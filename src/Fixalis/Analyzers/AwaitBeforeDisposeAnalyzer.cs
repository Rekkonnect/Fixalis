// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class AwaitBeforeDisposeAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string TaskNamespace = "System.Threading.Tasks";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeVariableDeclarator,
            OperationKind.VariableDeclarator);
    }

    private void AnalyzeVariableDeclarator(OperationAnalysisContext context)
    {
        if (context.Operation is not IVariableDeclaratorOperation
            {
                Symbol: { } local,
                Initializer.Value: { } initializer,
            })
        {
            return;
        }

        // `var _ = ...` declares a real variable, but it is a discard by
        // convention and the caller explicitly chose not to observe the task.
        if (local.Name is "_")
        {
            return;
        }

        // Only invocations create asynchronous work. Copying an existing task
        // into a local does not create new work whose owner could be disposed.
        if (!IsInvocation(initializer) || !IsTaskType(local.Type))
        {
            return;
        }

        var declarator = (VariableDeclaratorSyntax)context.Operation.Syntax;
        if (!IsWithinUsingScope(declarator))
        {
            return;
        }

        var semanticModel = context.Operation.SemanticModel;
        if (semanticModel is null)
        {
            return;
        }

        // Anything that touches the local after its declaration (await, return,
        // field assignment, discard, passing it on) means the task is observed
        // or escapes the using scope. Only a task that is never referenced again
        // is reported, which keeps the analyzer free of speculative reports.
        if (IsReferencedAfterDeclaration(
            declarator,
            local,
            semanticModel,
            context.CancellationToken))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0072(initializer.Syntax.GetLocation()));
    }

    private static bool IsInvocation(IOperation operation)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation is IInvocationOperation;
    }

    private static bool IsTaskType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType ||
            namedType.ContainingNamespace?.ToDisplayString() != TaskNamespace)
        {
            return false;
        }

        return namedType.MetadataName
            is "Task" or "Task`1" or "ValueTask" or "ValueTask`1";
    }

    private static bool IsWithinUsingScope(VariableDeclaratorSyntax declarator)
    {
        SyntaxNode? node = declarator;
        while (node is not null)
        {
            if (node.Parent is UsingStatementSyntax usingStatement)
            {
                return node == usingStatement.Statement;
            }

            // A lambda or local function may run after the owner has been
            // disposed, so declarations inside one are not inside the using
            // scope at execution time.
            if (node.Parent is AnonymousFunctionExpressionSyntax
                or LocalFunctionStatementSyntax)
            {
                return false;
            }

            if (node.Parent is BlockSyntax block &&
                node is StatementSyntax statement &&
                statement.Parent == block)
            {
                int statementIndex = block.Statements.IndexOf(statement);
                for (int i = statementIndex - 1; i >= 0; i--)
                {
                    if (block.Statements[i] is LocalDeclarationStatementSyntax usingDeclaration &&
                        usingDeclaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
                    {
                        return true;
                    }
                }
            }

            node = node.Parent;
        }

        return false;
    }

    private static bool IsReferencedAfterDeclaration(
        VariableDeclaratorSyntax declarator,
        ILocalSymbol local,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        SyntaxNode scope = declarator.FirstAncestorOrSelf<BlockSyntax>()
            ?? declarator.SyntaxTree.GetRoot(cancellationToken);

        foreach (var identifier in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (identifier.SpanStart <= declarator.Span.End ||
                identifier.Identifier.ValueText != local.Name)
            {
                continue;
            }

            var symbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
            if (SymbolEqualityComparer.Default.Equals(symbol, local))
            {
                return true;
            }
        }

        return false;
    }
}

