// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;
using System.Globalization;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DeepInheritanceAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// The .editorconfig key that sets how many source-declared base types a
    /// chain may have before it is reported. The value is a signed 32-bit
    /// integer (<see cref="int"/>) in <c>[1, int.MaxValue]</c>; anything else
    /// leaves the default in place.
    /// </summary>
    public const string SourceBaseDepthOptionName = "Fixalis_max_source_base_depth";

    /// <summary>
    /// The smallest accepted value of <see cref="SourceBaseDepthOptionName"/>.
    /// </summary>
    public const int SourceBaseDepthMinimum = 1;

    /// <summary>
    /// The largest accepted value of <see cref="SourceBaseDepthOptionName"/>,
    /// the full signed 32-bit integer range.
    /// </summary>
    public const int SourceBaseDepthMaximum = int.MaxValue;

    /// <summary>
    /// The number of source-declared base types at which an inheritance chain
    /// is considered deep when the option is absent. Metadata base types
    /// (framework types) and generated code are not counted.
    /// </summary>
    public const int SourceBaseDepthThreshold = 5;

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    private void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } type)
        {
            return;
        }

        if (GeneratedCodeHelpers.IsGenerated(type))
        {
            return;
        }

        var location = type.Locations.FirstOrDefault(static location => location.IsInSource);
        if (location?.SourceTree is null)
        {
            return;
        }

        if (CountSourceBaseTypes(type) < ReadThreshold(context, location.SourceTree))
        {
            return;
        }

        ReportDiagnostic(context, DiagnosticsFactory.CreateFXL0079(location));
    }

    private static int ReadThreshold(SymbolAnalysisContext context, SyntaxTree tree)
    {
        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider
            .GetOptions(tree);

        if (options.TryGetValue(SourceBaseDepthOptionName, out string? value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int threshold)
            && threshold >= SourceBaseDepthMinimum)
        {
            return threshold;
        }

        return SourceBaseDepthThreshold;
    }

    private static int CountSourceBaseTypes(INamedTypeSymbol type)
    {
        int count = 0;
        for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType.DeclaringSyntaxReferences.Length == 0)
            {
                break;
            }

            count++;
        }

        return count;
    }
}

