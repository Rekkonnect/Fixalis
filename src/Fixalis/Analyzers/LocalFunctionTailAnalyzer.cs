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
/// Reports a local function whose body is not preceded by a terminating
/// statement. The convention keeps local functions at the end of a body, after
/// the last executable statement, so a reader never has to check whether the
/// declarations are reachable.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class LocalFunctionTailAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeBody,
            SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeBody(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        if (method.Body is null)
        {
            return;
        }

        var statements = method.Body.Statements;
        for (int index = 0; index < statements.Count; index++)
        {
            if (statements[index] is not LocalFunctionStatementSyntax localFunction)
            {
                continue;
            }

            // The first local function is the one the rule is about; a body can
            // declare several, and only the first needs the terminating
            // statement before it.
            if (index > 0
                && statements[index - 1] is ReturnStatementSyntax or ThrowStatementSyntax)
            {
                return;
            }

            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0102(
                    localFunction.Identifier.GetLocation(),
                    localFunction.Identifier.ValueText));
            return;
        }
    }
}

