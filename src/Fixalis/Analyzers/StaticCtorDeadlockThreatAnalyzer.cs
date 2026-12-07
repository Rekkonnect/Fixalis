// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers.DiagnosticHelpers;
using Fixalis.Core.Semantic;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Xml.Linq;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
public sealed class StaticCtorDeadlockThreatAnalyzer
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

    private static void RegisterNodeActions(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeLockStatement,
            SyntaxKind.LockStatement);

        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);

        context.RegisterOperationAction(
            AnalyzePropertyReference,
            OperationKind.PropertyReference);
    }

    private static void AnalyzeLockStatement(SyntaxNodeAnalysisContext context)
    {
        var statement = context.Node as LockStatementSyntax;
        if (statement is null)
        {
            return;
        }

        if (!StaticInitializationHelpers.IsInStaticInitializationContext(statement))
        {
            return;
        }

        var diagnostic = DiagnosticsFactory.CreateFXL0006(
            statement.LockKeyword.GetLocation());
        ReportDiagnostic(context, diagnostic);
    }

    private static void AnalyzePropertyReference(OperationAnalysisContext context)
    {
        var propertyReference = context.Operation as IPropertyReferenceOperation;
        if (propertyReference is null)
        {
            return;
        }

        var node = propertyReference.GetPropertySyntaxNode();
        var isBlocking = IsBlocking(context, node, propertyReference);
        if (!isBlocking)
        {
            return;
        }

        var location = node.GetLocation();
        var diagnostic = DiagnosticsFactory.CreateFXL0006(location);
        ReportDiagnostic(context, diagnostic);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context)
    {
        // Implicit invocations such as foreach's GetEnumerator/MoveNext and
        // collection-initializer Add calls are operations but not invocation
        // expressions. They cannot block the static initializer in the way this
        // analyzer reports, and treating their syntax as an invocation used to
        // throw AD0001.
        if (context.Operation is not IInvocationOperation invocation
            || invocation.Syntax is not InvocationExpressionSyntax node)
        {
            return;
        }

        var isBlocking = IsBlocking(context, node, invocation);
        if (!isBlocking)
        {
            return;
        }

        var location = node.GetInvocationOnlyLocation();
        var diagnostic = DiagnosticsFactory.CreateFXL0006(location);
        ReportDiagnostic(context, diagnostic);
    }

    private static bool IsBlocking(
        OperationAnalysisContext context,
        [NotNull]
        SyntaxNode? node,
        IOperation operation)
    {
        FixalisAssert.NotNull(node);
        return StaticInitializationHelpers.IsInStaticInitializationContext(node)
            && ThreadBlockingHelpers.IsBlocking(operation, context.CancellationToken)
            ;
    }
}

