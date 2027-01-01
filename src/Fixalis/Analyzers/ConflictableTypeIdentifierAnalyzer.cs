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
public sealed class ConflictableTypeIdentifierAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterCompilationStartAction(static compilationContext =>
        {
            var globalUsingNamespaces =
                GetGlobalUsingNamespaces(compilationContext.Compilation);

            compilationContext.RegisterSyntaxNodeAction(
                nodeContext => AnalyzeIdentifierUsage(nodeContext, globalUsingNamespaces),
                SyntaxKind.IdentifierName,
                SyntaxKind.GenericName);
        });
    }

    private static void AnalyzeIdentifierUsage(
        SyntaxNodeAnalysisContext context,
        IReadOnlyList<INamespaceSymbol> globalUsingNamespaces)
    {
        if (context.Node is not SimpleNameSyntax identifierUsage)
        {
            return;
        }

        if (IsQualifiedOrAliasedSpelling(
            identifierUsage, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        if (context.SemanticModel.GetSymbolInfo(identifierUsage, context.CancellationToken).Symbol
            is not INamedTypeSymbol usedType)
        {
            return;
        }

        // A nested type is addressed through its containing type and does not
        // compete with imported or declared types for a simple identifier.
        if (usedType.ContainingType is not null)
        {
            return;
        }

        var identifier = identifierUsage.Identifier;

        // Contextual keywords such as 'var' or 'nint' bind to a type whose name
        // differs from the written identifier, so they name no type themselves.
        if (!string.Equals(identifier.ValueText, usedType.Name, StringComparison.Ordinal))
        {
            return;
        }

        if (!HasTypeConflict(context, identifierUsage, usedType, globalUsingNamespaces))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0026(identifier.GetLocation(), usedType.Name));
    }

    /// <summary>
    /// Determines whether the identifier spells the type in full or through an
    /// alias, in which case it can never be confused with another type.
    /// </summary>
    private static bool IsQualifiedOrAliasedSpelling(
        SimpleNameSyntax identifierUsage,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (semanticModel.GetAliasInfo(identifierUsage, cancellationToken) is not null)
        {
            return true;
        }

        var isQualified = identifierUsage.Parent switch
        {
            QualifiedNameSyntax qualifiedName
                => qualifiedName.Right == identifierUsage,
            AliasQualifiedNameSyntax aliasQualifiedName
                => aliasQualifiedName.Name == identifierUsage,
            MemberAccessExpressionSyntax memberAccess
                => memberAccess.Name == identifierUsage,
            _ => false,
        };

        if (isQualified)
        {
            return true;
        }

        return identifierUsage.FirstAncestorOrSelf<UsingDirectiveSyntax>() is not null;
    }

    private static bool HasTypeConflict(
        SyntaxNodeAnalysisContext context,
        SimpleNameSyntax identifierUsage,
        INamedTypeSymbol usedType,
        IReadOnlyList<INamespaceSymbol> globalUsingNamespaces)
    {
        // Namespaces store type definitions, while a usage can name a constructed
        // generic such as List<int>; the definition is the comparable symbol.
        var usedDefinition = usedType.OriginalDefinition;

        // The namespaces enclosing the usage make their members accessible by
        // simple name, from the innermost declaration outward.
        for (var enclosingNamespace = GetEnclosingNamespace(context, identifierUsage);
            enclosingNamespace is not null && !enclosingNamespace.IsGlobalNamespace;
            enclosingNamespace = enclosingNamespace.ContainingNamespace)
        {
            if (HasOtherType(enclosingNamespace, usedDefinition))
            {
                return true;
            }
        }

        if (HasOtherType(context.Compilation.GlobalNamespace, usedDefinition))
        {
            return true;
        }

        foreach (var usingDirective in GetApplicableUsings(identifierUsage))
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
                && HasOtherType(importedNamespace, usedDefinition))
            {
                return true;
            }
        }

        return globalUsingNamespaces.Any(
            importedNamespace => HasOtherType(importedNamespace, usedDefinition));
    }

    private static bool HasOtherType(
        INamespaceSymbol containingNamespace,
        INamedTypeSymbol usedDefinition)
    {
        return containingNamespace.GetTypeMembers(usedDefinition.Name)
            .Any(type => !SymbolEqualityComparer.Default.Equals(type, usedDefinition));
    }

    private static INamespaceSymbol? GetEnclosingNamespace(
        SyntaxNodeAnalysisContext context,
        SyntaxNode node)
    {
        var namespaceDeclaration = node.Ancestors()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();

        if (namespaceDeclaration is null)
        {
            return null;
        }

        return context.SemanticModel.GetDeclaredSymbol(
            namespaceDeclaration,
            context.CancellationToken) as INamespaceSymbol;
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

    /// <summary>
    /// Resolves the namespaces imported by global using directives once per
    /// compilation; they apply to every usage regardless of the declaring tree.
    /// </summary>
    private static IReadOnlyList<INamespaceSymbol> GetGlobalUsingNamespaces(
        Compilation compilation)
    {
        var importedNamespaces = new List<INamespaceSymbol>();

        foreach (var tree in compilation.SyntaxTrees)
        {
            var globalUsings = tree.GetRoot()
                .DescendantNodes()
                .OfType<UsingDirectiveSyntax>()
                .Where(usingDirective
                    => usingDirective.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
                .ToList();

            if (globalUsings is [])
            {
                continue;
            }

            // Global using directives are few; resolving them once per tree is
            // cheaper than re-running the analyzer over every usage.
#pragma warning disable RS1030
            var semanticModel = compilation.GetSemanticModel(tree);
#pragma warning restore RS1030

            foreach (var usingDirective in globalUsings)
            {
                if (usingDirective.Alias is not null
                    || usingDirective.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
                    || usingDirective.Name is null)
                {
                    continue;
                }

                if (semanticModel.GetSymbolInfo(usingDirective.Name).Symbol
                    is INamespaceSymbol importedNamespace)
                {
                    importedNamespaces.Add(importedNamespace);
                }
            }
        }

        return importedNamespaces;
    }
}

