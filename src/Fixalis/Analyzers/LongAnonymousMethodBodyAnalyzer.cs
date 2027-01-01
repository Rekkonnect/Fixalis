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
/// Reports an anonymous method whose block body is longer than the configured
/// line threshold. It is the `delegate (...)` counterpart of
/// `LongLambdaBodyAnalyzer`, reported separately so a project can treat the
/// two spellings differently.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class LongAnonymousMethodBodyAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeAnonymousMethod,
            SyntaxKind.AnonymousMethodExpression);
    }

    private static void AnalyzeAnonymousMethod(SyntaxNodeAnalysisContext context)
    {
        var anonymousMethod = (AnonymousMethodExpressionSyntax)context.Node;
        if (anonymousMethod.Block is null)
        {
            return;
        }

        int threshold = LongBodyThresholds.ReadThreshold(context);
        int lines = LongBodyThresholds.CountLines(anonymousMethod.Block);
        if (lines <= threshold)
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0099(
                anonymousMethod.Block.GetLocation(),
                lines,
                threshold));
    }
}

