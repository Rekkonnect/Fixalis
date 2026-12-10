// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports sibling overrides whose bodies are exactly equivalent.
/// <para>
/// Only exact <see cref="SyntaxFactory.AreEquivalent(SyntaxNode, SyntaxNode)"/>
/// matches are reported. Conservative token-similarity near matches are
/// deliberately not reported because token similarity is not semantic
/// equivalence and would make this opt-in rule noisy.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DuplicateOverrideLogicAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// A body shorter than this many statements is treated as a common prologue
    /// rather than duplicated logic.
    /// </summary>
    public const int MinimumStatements = 4;

    /// <summary>
    /// A body shorter than this many tokens is too small for an exact
    /// equivalence to be meaningful.
    /// </summary>
    public const int MinimumTokens = 40;

    /// <summary>
    /// Maximum reports per compilation. The rule is opt-in Info and must never
    /// flood a large solution.
    /// </summary>
    public const int MaximumReports = 20;

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterCompilationStartAction(static compilationContext =>
        {
            var overrides = new ConcurrentBag<OverrideBody>();

            compilationContext.RegisterSymbolAction(
                symbolContext =>
                {
                    if (symbolContext.Symbol is not IMethodSymbol
                        {
                            IsOverride: true,
                            MethodKind: MethodKind.Ordinary,
                        } method)
                    {
                        return;
                    }

                    if (GeneratedCodeHelpers.IsGenerated(method)
                        || method.OverriddenMethod is null)
                    {
                        return;
                    }

                    foreach (var reference in method.DeclaringSyntaxReferences)
                    {
                        if (reference.GetSyntax(symbolContext.CancellationToken)
                            is not MethodDeclarationSyntax { Body: { } body })
                        {
                            continue;
                        }

                        if (body.Statements.Count < MinimumStatements
                            || body.DescendantTokens().Count() < MinimumTokens)
                        {
                            continue;
                        }

                        var location = method.Locations.FirstOrDefault(
                            static location => location.IsInSource);
                        if (location is not null)
                        {
                            overrides.Add(new OverrideBody(
                                method.OverriddenMethod.OriginalDefinition,
                                method.ContainingType.ToDisplayString() + "." + method.Name,
                                body,
                                location));
                        }
                    }
                },
                SymbolKind.Method);

            compilationContext.RegisterCompilationEndAction(
                endContext => ReportDuplicates(endContext, overrides));
        });
    }

    private static void ReportDuplicates(
        CompilationAnalysisContext context,
        ConcurrentBag<OverrideBody> bag)
    {
        if (bag.IsEmpty)
        {
            return;
        }

        var groups = bag.GroupBy(
            static entry => entry.OverriddenMethod,
            SymbolEqualityComparer.Default);

        int reports = 0;
        foreach (var group in groups)
        {
            if (reports >= MaximumReports)
            {
                break;
            }

            // Report the shortest body first; the tie-breaker is source order,
            // which keeps the reported location deterministic.
            var remaining = group
                .OrderBy(static entry => entry.TokenCount)
                .ThenBy(static entry => entry.Location.SourceTree?.FilePath, StringComparer.Ordinal)
                .ThenBy(static entry => entry.Location.SourceSpan.Start)
                .ToList();

            while (remaining.Count >= 2)
            {
                if (reports >= MaximumReports)
                {
                    break;
                }

                var first = remaining[0];
                var duplicates = new List<OverrideBody>();
                for (int index = 1; index < remaining.Count; index++)
                {
                    if (SyntaxFactory.AreEquivalent(first.Body, remaining[index].Body))
                    {
                        duplicates.Add(remaining[index]);
                    }
                }

                if (duplicates.Count == 0)
                {
                    remaining.RemoveAt(0);
                    continue;
                }

                var cluster = new List<OverrideBody> { first };
                cluster.AddRange(duplicates);

                var groupNames = string.Join(
                    ", ",
                    cluster
                        .Select(static entry => entry.DisplayName)
                        .OrderBy(static name => name, StringComparer.Ordinal));

                foreach (var entry in cluster)
                {
                    if (reports >= MaximumReports)
                    {
                        break;
                    }

                    ReportDiagnostic(
                        context,
                        DiagnosticsFactory.CreateFXL0081(entry.Location, groupNames));
                    reports++;
                }

                remaining.RemoveAt(0);
                foreach (var duplicate in duplicates)
                {
                    remaining.Remove(duplicate);
                }
            }
        }
    }

    private sealed class OverrideBody
    {
        public OverrideBody(
            IMethodSymbol overriddenMethod,
            string displayName,
            BlockSyntax body,
            Location location)
        {
            OverriddenMethod = overriddenMethod;
            DisplayName = displayName;
            Body = body;
            TokenCount = body.DescendantTokens().Count();
            Location = location;
        }

        public IMethodSymbol OverriddenMethod { get; }
        public string DisplayName { get; }
        public BlockSyntax Body { get; }
        public int TokenCount { get; }
        public Location Location { get; }
    }
}

