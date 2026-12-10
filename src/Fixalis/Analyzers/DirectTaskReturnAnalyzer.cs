// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports a non-async method or local function (including explicit interface
/// implementations) that directly returns the result of an invocation when it
/// is declared to return
/// <see cref="System.Threading.Tasks.Task"/> or Task&lt;T&gt;. Returns of
/// fields, array elements, properties and <c>await</c> expressions are allowed.
/// Accessors and lambdas are outside the rule's narrow scope.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DirectTaskReturnAnalyzer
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
            AnalyzeReturnOperation,
            OperationKind.Return);
    }

    private void AnalyzeReturnOperation(OperationAnalysisContext context)
    {
        if (context.Operation is not IReturnOperation { ReturnedValue: { } returnedValue })
        {
            return;
        }

        // Operation actions always carry the model that produced the operation.
        SemanticModel semanticModel = context.Operation.SemanticModel!;

        IMethodSymbol? method = GetOwningMethod(
            context.Operation,
            semanticModel,
            context.CancellationToken);

        if (method is null)
        {
            return;
        }

        // An async method already has a state machine that observes the task.
        if (method.IsAsync)
        {
            return;
        }

        if (!IsTaskType(method.ReturnType))
        {
            return;
        }

        if (!IsInvocation(returnedValue))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0073(returnedValue.Syntax.GetLocation()));
    }

    private static IMethodSymbol? GetOwningMethod(
        IOperation operation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        for (SyntaxNode? node = operation.Syntax.Parent; node is not null; node = node.Parent)
        {
            // Accessors and lambdas have different calling conventions and are
            // outside the narrow scope of this rule.
            if (node is AccessorDeclarationSyntax or AnonymousFunctionExpressionSyntax)
            {
                return null;
            }

            if (node is MethodDeclarationSyntax or LocalFunctionStatementSyntax)
            {
                return semanticModel.GetDeclaredSymbol(node, cancellationToken) as IMethodSymbol;
            }
        }

        return null;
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

        return namedType.MetadataName is "Task" or "Task`1";
    }
}

