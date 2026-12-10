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
public sealed class ConflictableTypeIdentifierAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeTypeDeclaration,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.DelegateDeclaration);
    }

    private void AnalyzeTypeDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken)
            is not INamedTypeSymbol namedType)
        {
            return;
        }

        // A nested type is addressed through its containing type and does not
        // compete with imported or declared types for a simple identifier.
        if (namedType.ContainingType is not null)
        {
            return;
        }

        if (!HasTypeConflict(context, namedType))
        {
            return;
        }

        var location = namedType.Locations.FirstOrDefault();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0026(location, namedType.Name));
        }
    }

    private static bool HasTypeConflict(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol namedType)
    {
        // The containing namespace and its ancestors make source-declared and
        // referenced types accessible by simple name.
        for (var containingNamespace = namedType.ContainingNamespace;
            containingNamespace is not null && !containingNamespace.IsGlobalNamespace;
            containingNamespace = containingNamespace.ContainingNamespace)
        {
            if (HasOtherType(containingNamespace, namedType))
            {
                return true;
            }
        }

        if (HasOtherType(context.Compilation.GlobalNamespace, namedType))
        {
            return true;
        }

        foreach (var usingDirective in GetApplicableUsings(context.Node))
        {
            if (usingDirective.Alias is not null
                || usingDirective.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
                || usingDirective.Name is null)
            {
                continue;
            }

            var symbol = context.SemanticModel.GetSymbolInfo(
                usingDirective.Name,
                context.CancellationToken).Symbol;

            if (symbol is INamespaceSymbol importedNamespace
                && HasOtherType(importedNamespace, namedType))
            {
                return true;
            }
        }

        foreach (var usingDirective in GetGlobalUsings(context))
        {
            if (usingDirective.Alias is not null
                || usingDirective.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
                || usingDirective.Name is null)
            {
                continue;
            }

            // Global using directives are few; resolving them once per tree is
            // cheaper than re-running the analyzer over every declaration.
#pragma warning disable RS1030
            var semanticModel = context.Compilation.GetSemanticModel(
                usingDirective.SyntaxTree);
#pragma warning restore RS1030
            var symbol = semanticModel.GetSymbolInfo(
                usingDirective.Name,
                context.CancellationToken).Symbol;

            if (symbol is INamespaceSymbol importedNamespace
                && HasOtherType(importedNamespace, namedType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasOtherType(
        INamespaceSymbol containingNamespace,
        INamedTypeSymbol namedType)
    {
        return containingNamespace.GetTypeMembers(namedType.Name)
            .Any(type => !SymbolEqualityComparer.Default.Equals(type, namedType));
    }

    private static IEnumerable<UsingDirectiveSyntax> GetApplicableUsings(SyntaxNode node)
    {
        foreach (var ancestor in node.AncestorsAndSelf())
        {
            switch (ancestor)
            {
                case CompilationUnitSyntax compilationUnit:
                    foreach (var usingDirective in compilationUnit.Usings)
                    {
                        yield return usingDirective;
                    }
                    yield break;

                case BaseNamespaceDeclarationSyntax namespaceDeclaration:
                    foreach (var usingDirective in namespaceDeclaration.Usings)
                    {
                        yield return usingDirective;
                    }
                    break;
            }
        }
    }

    private static IEnumerable<UsingDirectiveSyntax> GetGlobalUsings(
        SyntaxNodeAnalysisContext context)
    {
        foreach (var tree in context.Compilation.SyntaxTrees)
        {
            var root = tree.GetRoot(context.CancellationToken);
            foreach (var usingDirective in root.DescendantNodes()
                .OfType<UsingDirectiveSyntax>())
            {
                if (usingDirective.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
                {
                    yield return usingDirective;
                }
            }
        }
    }
}

