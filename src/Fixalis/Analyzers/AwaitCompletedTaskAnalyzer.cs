// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports awaiting a task that is already complete - <c>Task.CompletedTask</c>
/// or <c>Task.FromResult(...)</c>, optionally through <c>ConfigureAwait</c>. The
/// await never yields, so the method is not asynchronous in any observable way;
/// <c>Task.Yield</c> is the documented way to yield, and a method that returns a
/// task without awaiting anything should not carry <c>async</c> at all.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class AwaitCompletedTaskAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string TaskMetadataName = "System.Threading.Tasks.Task";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeAwait,
            SyntaxKind.AwaitExpression);
    }

    private static void AnalyzeAwait(SyntaxNodeAnalysisContext context)
    {
        var awaitExpression = (AwaitExpressionSyntax)context.Node;

        if (FindCompletedTask(awaitExpression.Expression) is not { } target)
        {
            return;
        }

        if (!IsCompletedTask(target, context))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0105(target.GetLocation()));
    }

    private static ExpressionSyntax? FindCompletedTask(ExpressionSyntax expression)
    {
        var current = expression;

        while (true)
        {
            switch (current)
            {
                case InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax configureAwait,
                } when configureAwait.Name.Identifier.ValueText == "ConfigureAwait":
                    current = configureAwait.Expression;
                    continue;

                case MemberAccessExpressionSyntax completedTask
                    when completedTask.Name.Identifier.ValueText == "CompletedTask":
                    return completedTask;

                case InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax fromResult,
                } when fromResult.Name.Identifier.ValueText == "FromResult":
                    return current;

                default:
                    return null;
            }
        }
    }

    private static bool IsCompletedTask(
        ExpressionSyntax target,
        SyntaxNodeAnalysisContext context)
    {
        var symbol = context.SemanticModel.GetSymbolInfo(
            target,
            context.CancellationToken).Symbol;

        return symbol switch
        {
            IPropertySymbol property
                => property.Name == "CompletedTask"
                    && IsTask(property.ContainingType),
            IMethodSymbol method
                => method.Name == "FromResult"
                    && IsTask(method.ContainingType),
            _ => false,
        };
    }

    private static bool IsTask(ITypeSymbol? type)
        => type?.ToDisplayString() == TaskMetadataName;
}

