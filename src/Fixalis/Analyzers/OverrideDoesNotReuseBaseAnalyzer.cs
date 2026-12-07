// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class OverrideDoesNotReuseBaseAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// A base body with fewer statements than this is treated as trivial
    /// unless it contains an invocation or assignment.
    /// </summary>
    public const int MinimumBaseStatements = 2;

    /// <summary>
    /// Members whose overrides commonly replace the base implementation
    /// entirely instead of extending it.
    /// </summary>
    private static readonly string[] ExemptMemberNames =
    [
        "Equals",
        "GetHashCode",
        "ToString",
        "Dispose",
        "Finalize",
        "Clone",
        "CompareTo",
        "GetEnumerator",
    ];

    /// <summary>
    /// Event-raising hooks conventionally add behavior instead of calling the
    /// base hook, so names starting with this prefix are exempt.
    /// </summary>
    private const string ExemptPrefix = "On";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeSymbol,
            SymbolKind.Method,
            SymbolKind.Property,
            SymbolKind.Event);
    }

    private void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        var symbol = context.Symbol;
        if (!symbol.IsOverride || symbol.IsStatic)
        {
            return;
        }

        if (IsExempt(symbol.Name) || GeneratedCodeHelpers.IsGenerated(symbol))
        {
            return;
        }

        bool? baseBodyIsNonTrivial = FindNearestBaseBodyIsNonTrivial(
            symbol, context.CancellationToken);
        if (baseBodyIsNonTrivial is not true)
        {
            return;
        }

        bool isIndexer = symbol is IPropertySymbol { IsIndexer: true };
        foreach (var reference in symbol.DeclaringSyntaxReferences)
        {
            var node = reference.GetSyntax(context.CancellationToken);
            if (UsesBaseMember(node, symbol.Name, isIndexer))
            {
                continue;
            }

            var location = node.GetDeclarationIdentifier()?.GetLocation()
                ?? symbol.Locations.FirstOrDefault(static location => location.IsInSource);
            if (location is not null)
            {
                ReportDiagnostic(context, DiagnosticsFactory.CreateFXL0080(location));
            }
        }
    }

    private static bool IsExempt(string name)
    {
        foreach (string exemptName in ExemptMemberNames)
        {
            if (string.Equals(name, exemptName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return name.Length > ExemptPrefix.Length
            && name.StartsWith(ExemptPrefix, StringComparison.Ordinal);
    }

    private static bool? FindNearestBaseBodyIsNonTrivial(
        ISymbol symbol,
        CancellationToken cancellationToken)
    {
        for (var baseMember = GetOverriddenMember(symbol);
            baseMember is not null;
            baseMember = GetOverriddenMember(baseMember))
        {
            if (baseMember.DeclaringSyntaxReferences.Length == 0)
            {
                continue;
            }

            if (GeneratedCodeHelpers.IsGenerated(baseMember))
            {
                continue;
            }

            bool? isNonTrivial = IsNonTrivialBaseBody(baseMember, cancellationToken);
            if (isNonTrivial is not null)
            {
                return isNonTrivial;
            }
        }

        return null;
    }

    private static ISymbol? GetOverriddenMember(ISymbol symbol)
    {
        return symbol switch
        {
            IMethodSymbol method => method.OverriddenMethod,
            IPropertySymbol property => property.OverriddenProperty,
            IEventSymbol @event => @event.OverriddenEvent,
            _ => null,
        };
    }

    /// <summary>
    /// Returns whether the declaration has an executable body and whether that
    /// body is non-trivial, or <see langword="null"/> when there is no body.
    /// A body is non-trivial when it has at least two statements or contains an
    /// invocation or assignment, and it is not a single <c>throw</c>.
    /// </summary>
    private static bool? IsNonTrivialBaseBody(
        ISymbol symbol,
        CancellationToken cancellationToken)
    {
        var declaration = symbol.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax(cancellationToken))
            .OfType<MemberDeclarationSyntax>()
            .FirstOrDefault();

        if (declaration is null)
        {
            return null;
        }

        var blocks = declaration.DescendantNodes().OfType<BlockSyntax>().ToList();
        var expressionBodies = declaration.DescendantNodes()
            .OfType<ArrowExpressionClauseSyntax>()
            .ToList();

        if (blocks.Count == 0 && expressionBodies.Count == 0)
        {
            return null;
        }

        int statementCount = blocks.Sum(static block => block.Statements.Count);
        bool isSingleThrow = statementCount == 1
            && blocks.SelectMany(static block => block.Statements)
                .SingleOrDefault() is ThrowStatementSyntax;
        bool containsWork = blocks.Any(static block => block
                .DescendantNodes()
                .Any(static node => node is InvocationExpressionSyntax or AssignmentExpressionSyntax))
            || expressionBodies.Any(static expressionBody => expressionBody.Expression
                .DescendantNodesAndSelf()
                .Any(static node => node is InvocationExpressionSyntax or AssignmentExpressionSyntax));

        return !isSingleThrow && (statementCount >= MinimumBaseStatements || containsWork);
    }

    private static bool UsesBaseMember(
        SyntaxNode node,
        string memberName,
        bool isIndexer)
    {
        foreach (var descendant in node.DescendantNodes())
        {
            if (descendant is MemberAccessExpressionSyntax
                {
                    Expression: BaseExpressionSyntax,
                    Name.Identifier.ValueText: var accessedName,
                }
                && string.Equals(accessedName, memberName, StringComparison.Ordinal))
            {
                return true;
            }

            if (isIndexer
                && descendant is ElementAccessExpressionSyntax { Expression: BaseExpressionSyntax })
            {
                return true;
            }
        }

        return false;
    }
}

