// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Semantic;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

// We might want to support more members in the future so keep naming for this
// analyzer around members and not just methods, despite the diagnostic message

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
public sealed class MemberCanBeConvertedToStaticAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        RegisterNodeActions(context);
    }

    private void RegisterNodeActions(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeMemberDeclaration,
            SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMemberDeclaration(
        SyntaxNodeAnalysisContext context)
    {
        var node = context.Node;
        if (node.IsStatic())
        {
            return;
        }

        var declaredMember = context.SemanticModel.GetDeclaredSymbol(
            node, context.CancellationToken);
        if (declaredMember is null)
        {
            return;
        }

        if (declaredMember.IsAbstract || declaredMember.IsVirtual || declaredMember.IsOverride)
        {
            return;
        }

        var hasInstanceReferences = InstanceReferenceHelpers.HasInstanceReferences(
            node, context.SemanticModel, context.CancellationToken);

        if (!hasInstanceReferences)
        {
            var location = node.GetDeclarationIdentifier()?.GetLocation();
            FixalisAssert.NotNull(location);
            var diagnostic = DiagnosticsFactory.CreateFXL0004(location);
            ReportDiagnostic(context, diagnostic);
        }
    }
}

