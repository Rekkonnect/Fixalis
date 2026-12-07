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

        context.RegisterSymbolAction(
            AnalyzeMethod,
            SymbolKind.Method);
    }

    private void AnalyzeMethod(SymbolAnalysisContext context)
    {
        if (context.Symbol is not IMethodSymbol method)
        {
            return;
        }

        if (!method.IsOverride)
        {
            return;
        }

        if (method.DeclaringSyntaxReferences.Length == 0)
        {
            return;
        }

        var syntax = method.DeclaringSyntaxReferences[0].GetSyntax(context.CancellationToken);
        if (syntax is not MethodDeclarationSyntax declaration)
        {
            return;
        }

        var body = (SyntaxNode?)declaration.Body ?? declaration.ExpressionBody;
        if (body is null)
        {
            return;
        }

        if (!HasUnusedParameter(method, body))
        {
            return;
        }

        var location = method.Locations.FirstOrDefault();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0049(location));
        }
    }

    private static bool HasUnusedParameter(IMethodSymbol method, SyntaxNode body)
    {
        var referencedNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var identifier in body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
        {
            if (identifier.Parent is MemberAccessExpressionSyntax memberAccess &&
                memberAccess.Name == identifier)
            {
                continue;
            }

            if (identifier.Parent is MemberBindingExpressionSyntax)
            {
                continue;
            }

            referencedNames.Add(identifier.Identifier.ValueText);
        }

        return method.Parameters.Any(parameter => !referencedNames.Contains(parameter.Name));
    }
}

