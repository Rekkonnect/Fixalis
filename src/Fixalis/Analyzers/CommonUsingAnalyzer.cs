// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;
using System.Globalization;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports a namespace that enough project files import to deserve one global
/// using. The namespace is reported once per project, at one representative
/// using directive, so a batch fix can move every occurrence at the same time.
/// The thresholds are read from .editorconfig through AnalyzerConfigOptions; a
/// relative value above 1 is read as a percentage.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class CommonUsingAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// The .editorconfig keys for the thresholds. The absolute threshold is a
    /// signed 32-bit integer (<see cref="int"/>) in <c>[1, int.MaxValue]</c>.
    /// The relative threshold is parsed as a double-precision share
    /// (<see cref="double"/>) in <c>[0.0, 1.0]</c>; a value above 1 up to 100
    /// is a percentage and is divided by 100. A missing or malformed value
    /// leaves the shipped default in place.
    /// </summary>
    public const string AbsoluteThresholdOptionName = "Fixalis_common_using_absolute_threshold";
    public const string RelativeThresholdOptionName = "Fixalis_common_using_relative_threshold";
    public const string NamespacePropertyName = "Fixalis.CommonUsing.Namespace";
    public const int AbsoluteThresholdMinimum = 1;
    public const int AbsoluteThresholdMaximum = int.MaxValue;
    public const double RelativeThresholdMinimum = 0;
    public const double RelativeThresholdMaximum = 1;
    public const int DefaultAbsoluteThreshold = 150;
    public const double DefaultRelativeThreshold = 0.70;

    // A using that every file of a one-file project carries is not shared with
    // anything, so the relative rule starts once a project has two files.
    private const int MinimumProjectFilesForRelativeRule = 2;

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(AnalyzeCompilation);
    }

    private static void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        var reportsByTree = FindReports(
            context.Compilation,
            context.Options.AnalyzerConfigOptionsProvider);

        if (reportsByTree.Count is 0)
        {
            return;
        }

        context.RegisterSyntaxTreeAction(treeContext =>
        {
            if (!reportsByTree.TryGetValue(treeContext.Tree, out var reports))
            {
                return;
            }

            foreach (var report in reports)
            {
                treeContext.ReportDiagnostic(
                    DiagnosticsFactory.CreateFXL0095(
                        report.Location,
                        report.NamespaceName,
                        report.ImportingFiles,
                        report.ProjectFiles));
            }
        });
    }

    private static IReadOnlyDictionary<SyntaxTree, List<NamespaceReport>> FindReports(
        Compilation compilation,
        AnalyzerConfigOptionsProvider optionsProvider)
    {
        var thresholds = ReadThresholds(compilation, optionsProvider);
        var importingFiles = new Dictionary<string, int>(StringComparer.Ordinal);
        var representatives = new Dictionary<string, UsingRepresentative>(StringComparer.Ordinal);
        var globalNamespaces = new HashSet<string>(StringComparer.Ordinal);
        int projectFiles = 0;

        foreach (var tree in compilation.SyntaxTrees)
        {
            if (GeneratedCodeHelpers.IsGenerated(tree))
            {
                continue;
            }

            projectFiles++;

            if (tree.GetRoot() is not CompilationUnitSyntax root)
            {
                continue;
            }

            var seenInFile = new HashSet<string>(StringComparer.Ordinal);

            foreach (var directive in root.Usings)
            {
                if (directive.Name is null)
                {
                    continue;
                }

                string namespaceName = directive.Name.ToString();

                if (directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
                {
                    // The project already imports the namespace everywhere; a
                    // remaining per-file using is redundant, not common.
                    globalNamespaces.Add(namespaceName);
                    continue;
                }

                if (directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
                    || directive.Alias is not null)
                {
                    continue;
                }

                if (!seenInFile.Add(namespaceName))
                {
                    continue;
                }

                importingFiles.TryGetValue(namespaceName, out int filesSoFar);
                importingFiles[namespaceName] = filesSoFar + 1;

                var representative = new UsingRepresentative(
                    tree.FilePath,
                    directive.SpanStart,
                    directive.GetLocation());

                if (!representatives.TryGetValue(namespaceName, out var existing)
                    || representative.CompareTo(existing) < 0)
                {
                    representatives[namespaceName] = representative;
                }
            }
        }

        var reportsByTree = new Dictionary<SyntaxTree, List<NamespaceReport>>();
        if (projectFiles is 0)
        {
            return reportsByTree;
        }

        foreach (var import in importingFiles.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
        {
            string namespaceName = import.Key;
            int files = import.Value;

            if (globalNamespaces.Contains(namespaceName))
            {
                continue;
            }

            if (!ShouldReport(files, projectFiles, thresholds))
            {
                continue;
            }

            if (!representatives.TryGetValue(namespaceName, out var representative))
            {
                continue;
            }

            var tree = representative.Location.SourceTree;
            if (tree is null)
            {
                continue;
            }

            if (!reportsByTree.TryGetValue(tree, out var treeReports))
            {
                treeReports = new List<NamespaceReport>();
                reportsByTree.Add(tree, treeReports);
            }

            treeReports.Add(
                new NamespaceReport(
                    namespaceName,
                    files,
                    projectFiles,
                    representative.Location));
        }

        return reportsByTree;
    }

    private static bool ShouldReport(
        int importingFiles,
        int projectFiles,
        CommonUsingThresholds thresholds)
    {
        if (importingFiles >= thresholds.Absolute)
        {
            return true;
        }

        return projectFiles >= MinimumProjectFilesForRelativeRule
            && (double)importingFiles / projectFiles >= thresholds.Relative;
    }

    private static CommonUsingThresholds ReadThresholds(
        Compilation compilation,
        AnalyzerConfigOptionsProvider optionsProvider)
    {
        var options = GetThresholdOptions(compilation, optionsProvider);
        return new CommonUsingThresholds(
            ReadAbsoluteThreshold(options),
            ReadRelativeThreshold(options));
    }

    private static AnalyzerConfigOptions GetThresholdOptions(
        Compilation compilation,
        AnalyzerConfigOptionsProvider optionsProvider)
    {
        // The thresholds are project-wide. A section marked is_global, or the
        // section that applies to the first file the compiler exposes, wins.
        var globalOptions = optionsProvider.GlobalOptions;

        foreach (var tree in compilation.SyntaxTrees)
        {
            if (GeneratedCodeHelpers.IsGenerated(tree))
            {
                continue;
            }

            return new CascadingAnalyzerConfigOptions(
                globalOptions,
                optionsProvider.GetOptions(tree));
        }

        return globalOptions;
    }

    private static int ReadAbsoluteThreshold(AnalyzerConfigOptions options)
    {
        if (options.TryGetValue(AbsoluteThresholdOptionName, out string? value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int absolute)
            && absolute >= AbsoluteThresholdMinimum)
        {
            return absolute;
        }

        return DefaultAbsoluteThreshold;
    }

    private static double ReadRelativeThreshold(AnalyzerConfigOptions options)
    {
        if (!options.TryGetValue(RelativeThresholdOptionName, out string? value)
            || !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double relative)
            || relative < RelativeThresholdMinimum)
        {
            return DefaultRelativeThreshold;
        }

        // Accept both a share (0.70) and a percentage (70).
        relative = relative > RelativeThresholdMaximum ? relative / 100 : relative;
        return relative > RelativeThresholdMaximum ? DefaultRelativeThreshold : relative;
    }

    private readonly record struct CommonUsingThresholds(int Absolute, double Relative);

    private readonly record struct NamespaceReport(
        string NamespaceName,
        int ImportingFiles,
        int ProjectFiles,
        Location Location);

    private readonly record struct UsingRepresentative(
        string FilePath,
        int Position,
        Location Location)
        : IComparable<UsingRepresentative>
    {
        public int CompareTo(UsingRepresentative other)
        {
            int filePathComparison = string.CompareOrdinal(FilePath, other.FilePath);
            return filePathComparison is not 0
                ? filePathComparison
                : Position.CompareTo(other.Position);
        }
    }

    private sealed class CascadingAnalyzerConfigOptions(
        AnalyzerConfigOptions primary,
        AnalyzerConfigOptions fallback)
        : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, out string value)
        {
            return primary.TryGetValue(key, out value!)
                || fallback.TryGetValue(key, out value!);
        }
    }
}

