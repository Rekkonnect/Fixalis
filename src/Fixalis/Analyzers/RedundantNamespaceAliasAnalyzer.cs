// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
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
public sealed class RedundantNamespaceAliasAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeUsingDirective,
            SyntaxKind.UsingDirective);
    }

    private void AnalyzeUsingDirective(SyntaxNodeAnalysisContext context)
    {
        var usingDirective = (UsingDirectiveSyntax)context.Node;

        if (usingDirective.Alias is null)
        {
            return;
        }

        var aliasName = usingDirective.Alias.Name.Identifier.Text;

        if (usingDirective.Name is null)
        {
            return;
        }

        var qualifiedName = usingDirective.Name.ToString();
        var lastSegment = qualifiedName.Split('.').Last();

        if (aliasName != lastSegment)
        {
            return;
        }

        var location = usingDirective.Alias.Name.GetLocation();
        if (location is not null)
        {
            // The alias name equals the last segment of the aliased name, so the
            // directive looks redundant. Whether it can be dropped is a binding
            // question that this analyzer does not answer: the paired code fix
            // removes the directive only when the unaliased spelling resolves to
            // the same symbol everywhere in the document.
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0027(location, aliasName));
        }
    }
}

