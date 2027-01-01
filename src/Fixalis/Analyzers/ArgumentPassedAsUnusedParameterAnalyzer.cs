// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Collections.Immutable;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports an override method that never reads one of its inherited parameters
/// and passes a fixed (compile-time constant) value at the same position to its
/// base call. The override ignores the inherited parameter and substitutes its
/// own value, which suggests the parameter was forgotten.
/// </summary>
/// <remarks>
/// Only a base call to the overridden method is inspected, and only when the
/// argument is a compile-time constant bound to the same position as the ignored
/// parameter. A non-override method, a call to a different base method, a runtime
/// argument, a non-constant argument and a base call that passes the parameter
/// are all silent.
/// </remarks>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ArgumentPassedAsUnusedParameterAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeMethod,
            Microsoft.CodeAnalysis.CSharp.SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var declaration = (MethodDeclarationSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken)
            is not IMethodSymbol
            {
                IsOverride: true,
                OverriddenMethod: { } overriddenMethod,
            } method)
        {
            return;
        }

        var body = (SyntaxNode?)declaration.Body ?? declaration.ExpressionBody;
        if (body is null)
        {
            return;
        }

        var ignoredParameters = method.Parameters
            .Where(parameter => !IsReferenced(
                body,
                parameter,
                semanticModel,
                context.CancellationToken))
            .ToArray();

        if (ignoredParameters.Length == 0)
        {
            return;
        }

        foreach (var invocation in body.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
        {
            if (!TryGetBaseCallArguments(
                invocation,
                overriddenMethod,
                semanticModel,
                context.CancellationToken,
                out var arguments))
            {
                continue;
            }

            foreach (var parameter in ignoredParameters)
            {
                var argument = arguments.FirstOrDefault(candidate =>
                    !candidate.IsImplicit
                    && candidate.Syntax is ArgumentSyntax
                    && candidate.Parameter is not null
                    && candidate.Parameter.Ordinal == parameter.Ordinal);

                if (argument is null || argument.Parameter is null)
                {
                    continue;
                }

                if (!argument.Value.ConstantValue.HasValue)
                {
                    continue;
                }

                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0049(
                        argument.Syntax.GetLocation(),
                        parameter.Name));
            }
        }
    }

    private static bool TryGetBaseCallArguments(
        InvocationExpressionSyntax invocation,
        IMethodSymbol overriddenMethod,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out ImmutableArray<IArgumentOperation> arguments)
    {
        arguments = default;

        if (invocation.Expression is not MemberAccessExpressionSyntax
            {
                Expression: BaseExpressionSyntax,
            })
        {
            return false;
        }

        if (semanticModel.GetOperation(invocation, cancellationToken)
            is not IInvocationOperation invocationOperation
            || !SymbolEqualityComparer.Default.Equals(
                invocationOperation.TargetMethod,
                overriddenMethod))
        {
            return false;
        }

        arguments = invocationOperation.Arguments;
        return true;
    }

    private static bool IsReferenced(
        SyntaxNode body,
        IParameterSymbol parameter,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var identifier in body.DescendantNodesAndSelf()
            .OfType<IdentifierNameSyntax>())
        {
            var symbol = semanticModel.GetSymbolInfo(
                identifier,
                cancellationToken).Symbol;

            if (SymbolEqualityComparer.Default.Equals(symbol, parameter))
            {
                return true;
            }
        }

        return false;
    }
}

