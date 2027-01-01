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
/// Reports a local function that can be declared in a narrower block: every
/// reference to it sits inside one nested block, and moving the declaration to
/// the start of that block keeps every symbol it reads in scope.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class LocalFunctionScopeAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeMethod,
            SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        if (method.Body is null)
        {
            return;
        }

        var semanticModel = context.SemanticModel;
        var cancellationToken = context.CancellationToken;

        foreach (var statement in method.Body.Statements)
        {
            if (statement is not LocalFunctionStatementSyntax localFunction)
            {
                continue;
            }

            if (FindMoveTarget(localFunction, method, semanticModel, cancellationToken)
                is null)
            {
                continue;
            }

            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0103(
                    localFunction.Identifier.GetLocation(),
                    localFunction.Identifier.ValueText));
        }
    }

    /// <summary>
    /// The innermost block that contains every reference and does not contain
    /// the declaration, or <see langword="null"/> when no safe move exists.
    /// </summary>
    internal static BlockSyntax? FindMoveTarget(
        LocalFunctionStatementSyntax localFunction,
        MethodDeclarationSyntax method,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (method.Body is null
            || localFunction.Parent != method.Body
            || semanticModel.GetDeclaredSymbol(localFunction, cancellationToken)
                is not IMethodSymbol localSymbol)
        {
            return null;
        }

        var references = method.Body.DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Where(identifier => !localFunction.Span.Contains(identifier.Span))
            .Where(identifier => IsReferenceTo(
                semanticModel, identifier, localSymbol, cancellationToken))
            .ToList();

        if (references.Count is 0)
        {
            return null;
        }

        // A recursive function can still be moved, but the move then depends on
        // the declaration being visible to itself at the new position; refuse it
        // instead of reasoning about the recursion.
        if (IsRecursive(localFunction, localSymbol, semanticModel, cancellationToken))
        {
            return null;
        }

        BlockSyntax? target = references[0].FirstAncestorOrSelf<BlockSyntax>();
        while (target is not null
            && target != method.Body
            && !references.All(reference => target.Span.Contains(reference.Span)))
        {
            target = target.Parent?.FirstAncestorOrSelf<BlockSyntax>();
        }

        if (target is null || target == method.Body)
        {
            return null;
        }

        return KeepsSymbolsInScope(localFunction, target, semanticModel, cancellationToken)
            ? target
            : null;
    }

    private static bool IsRecursive(
        LocalFunctionStatementSyntax localFunction,
        IMethodSymbol localSymbol,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        return localFunction.DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Any(identifier => IsReferenceTo(
                semanticModel, identifier, localSymbol, cancellationToken));
    }

    /// <summary>
    /// Whether the identifier binds to the local function. A generic local
    /// function is referenced through a constructed method symbol (for example
    /// <c>Local&lt;string&gt;</c>), so the original definitions are compared.
    /// </summary>
    private static bool IsReferenceTo(
        SemanticModel semanticModel,
        IdentifierNameSyntax identifier,
        IMethodSymbol localSymbol,
        CancellationToken cancellationToken)
    {
        return SymbolEqualityComparer.Default.Equals(
            semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol?.OriginalDefinition,
            localSymbol);
    }

    /// <summary>
    /// Every local the moved body reads has to be declared before the target
    /// block starts; a method parameter is visible everywhere in the method.
    /// </summary>
    private static bool KeepsSymbolsInScope(
        LocalFunctionStatementSyntax localFunction,
        BlockSyntax target,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var identifier in localFunction.DescendantNodes()
            .OfType<IdentifierNameSyntax>())
        {
            var symbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
            switch (symbol)
            {
                case IParameterSymbol:
                    break;

                case ILocalSymbol local:
                    var declaration = local.DeclaringSyntaxReferences
                        .FirstOrDefault()?
                        .Span;

                    if (declaration is null || declaration.Value.Start >= target.SpanStart)
                    {
                        return false;
                    }

                    break;
            }
        }

        return true;
    }
}

