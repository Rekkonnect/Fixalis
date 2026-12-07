// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class GlobalUsingInFileWithOtherElementsAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxTreeAction(AnalyzeSyntaxTree);
    }

    private void AnalyzeSyntaxTree(SyntaxTreeAnalysisContext context)
    {
        var root = context.Tree.GetRoot(context.CancellationToken) as CompilationUnitSyntax;
        if (root is null)
        {
            return;
        }

        UsingDirectiveSyntax? globalUsing = null;
        bool hasOtherElements = false;

        foreach (var directive in root.Usings)
        {
            if (directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
            {
                globalUsing = directive;
            }
        }

        if (globalUsing is null)
        {
            return;
        }

        foreach (var member in root.Members)
        {
            hasOtherElements = true;
            break;
        }

        if (hasOtherElements && globalUsing is not null)
        {
            var location = globalUsing.GlobalKeyword.GetLocation();
            if (location is not null)
            {
                context.ReportDiagnostic(
                    DiagnosticsFactory.CreateFXL0025(location));
            }
        }
    }
}

