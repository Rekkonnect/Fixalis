// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports local functions that are nested below more than two enclosing local
/// functions. A local function declared directly in a method, accessor, lambda
/// or top-level statement has depth zero, so a chain of four declarations
/// reports only the third and fourth functions.
/// <para>
/// Only local functions count toward the depth. Lambdas, local types and
/// blocks between two local functions do not increase it, and sibling local
/// functions are independent.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class LocalFunctionNestingDepthAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// The maximum number of enclosing local functions a local function may
    /// have before it is reported.
    /// </summary>
    public const int MaximumNestingDepth = 2;

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeLocalFunction,
            SyntaxKind.LocalFunctionStatement);
    }

    private void AnalyzeLocalFunction(SyntaxNodeAnalysisContext context)
    {
        var localFunction = (LocalFunctionStatementSyntax)context.Node;
        if (GetNestingDepth(localFunction) <= MaximumNestingDepth)
        {
            return;
        }

        ReportDiagnostic(
            context,
            DiagnosticsFactory.CreateFXL0077(localFunction.Identifier.GetLocation()));
    }

    private static int GetNestingDepth(LocalFunctionStatementSyntax localFunction)
    {
        int depth = 0;
        for (var ancestor = localFunction.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor is LocalFunctionStatementSyntax)
            {
                depth++;
            }
            else if (ancestor is MemberDeclarationSyntax)
            {
                break;
            }
        }

        return depth;
    }
}

