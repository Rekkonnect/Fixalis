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
/// Reports an async lambda or anonymous method passed where the call will not
/// await it - most often <c>List&lt;T&gt;.ForEach</c>, <c>Array.ForEach</c>,
/// <c>Parallel.ForEach</c> and <c>Task.ContinueWith</c>. The delegate conversion
/// makes the body <c>async void</c>: the loop finishes before the work does,
/// nothing observes completion, and an exception thrown inside it cannot surface
/// at the call site.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class AsyncVoidDelegateAnalyzer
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
            AnalyzeInvocation,
            SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken)
                .Symbol is not IMethodSymbol method)
        {
            return;
        }

        for (var i = 0; i < invocation.ArgumentList.Arguments.Count; i++)
        {
            var argument = invocation.ArgumentList.Arguments[i];

            if (argument.Expression is not AnonymousFunctionExpressionSyntax function
                || !function.Modifiers.Any(SyntaxKind.AsyncKeyword))
            {
                continue;
            }

            var parameter = FindParameter(method, argument, i);
            if (parameter is null)
            {
                continue;
            }

            if (!IsUnobserved(method, parameter))
            {
                continue;
            }

            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0106(
                    function.GetLocation(),
                    method.Name));
        }
    }

    private static IParameterSymbol? FindParameter(
        IMethodSymbol method,
        ArgumentSyntax argument,
        int position)
    {
        if (argument.NameColon is { } nameColon)
        {
            var name = nameColon.Name.Identifier.ValueText;

            return method.Parameters.FirstOrDefault(parameter => parameter.Name == name);
        }

        if (method.Parameters.Length <= position)
        {
            return null;
        }

        return method.Parameters[position];
    }

    private static bool IsUnobserved(IMethodSymbol method, IParameterSymbol parameter)
    {
        // A void-returning delegate can never be awaited by the callee: the
        // lambda becomes async void at the conversion.
        if (parameter.Type is INamedTypeSymbol
            {
                DelegateInvokeMethod.ReturnsVoid: true,
            })
        {
            return true;
        }

        // ContinueWith returns before the continuation finishes, and an async
        // continuation adds a nested task nobody awaits.
        return method.Name == "ContinueWith"
            && method.ContainingType?.ToDisplayString() == TaskMetadataName;
    }
}

