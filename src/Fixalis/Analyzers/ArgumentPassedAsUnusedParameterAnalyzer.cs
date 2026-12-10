// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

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
        var method = context.SemanticModel.GetDeclaredSymbol(
            declaration,
            context.CancellationToken) as IMethodSymbol;

        if (method is null || !method.IsOverride || method.OverriddenMethod is null)
        {
            return;
        }

        var body = (SyntaxNode?)declaration.Body ?? declaration.ExpressionBody;
        if (body is null)
        {
            return;
        }

        var unusedParameters = method.Parameters
            .Where(parameter => !IsReferenced(
                body,
                parameter,
                context.SemanticModel,
                context.CancellationToken))
            .ToArray();

        if (unusedParameters.Length == 0)
        {
            return;
        }

        foreach (var invocation in body.DescendantNodesAndSelf()
            .OfType<InvocationExpressionSyntax>())
        {
            if (invocation.Expression is not MemberAccessExpressionSyntax
                {
                    Expression: BaseExpressionSyntax,
                })
            {
                continue;
            }

            if (context.SemanticModel.GetOperation(
                invocation,
                context.CancellationToken) is not IInvocationOperation operation)
            {
                continue;
            }

            if (!SymbolEqualityComparer.Default.Equals(
                operation.TargetMethod.OriginalDefinition,
                method.OverriddenMethod.OriginalDefinition))
            {
                continue;
            }

            foreach (var parameter in unusedParameters)
            {
                var argument = operation.Arguments.FirstOrDefault(candidate =>
                    candidate.Parameter?.Ordinal == parameter.Ordinal);

                if (argument is null
                    || !SymbolEqualityComparer.Default.Equals(
                        argument.Value.Type,
                        parameter.Type))
                {
                    continue;
                }

                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0049(
                        argument.Syntax.GetLocation()));
            }
        }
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

