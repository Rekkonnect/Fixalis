// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using System.Globalization;

namespace Fixalis.Analyzers;

/// <summary>
/// Shared configuration for the long-body rules. The threshold is read from
/// .editorconfig, so a project can raise it; a lower value catches shorter
/// bodies.
/// </summary>
internal static class LongBodyThresholds
{
    public const string LineThresholdOptionName = "Fixalis_long_body_line_threshold";

    /// <summary>
    /// The smallest accepted threshold of <see cref="LineThresholdOptionName"/>.
    /// The value is parsed as a signed 32-bit integer (<see cref="int"/>) in
    /// <c>[1, int.MaxValue]</c>.
    /// </summary>
    public const int LineThresholdMinimum = 1;

    /// <summary>
    /// The largest accepted threshold, the full signed 32-bit integer range.
    /// </summary>
    public const int LineThresholdMaximum = int.MaxValue;

    public const int DefaultLineThreshold = 4;

    public static int ReadThreshold(SyntaxNodeAnalysisContext context)
    {
        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider
            .GetOptions(context.Node.SyntaxTree);

        if (options.TryGetValue(LineThresholdOptionName, out string? value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int threshold)
            && threshold >= LineThresholdMinimum)
        {
            return threshold;
        }

        return DefaultLineThreshold;
    }

    /// <summary>
    /// Counts the lines the body's statements occupy, from the first statement
    /// to the last one. The braces and blank lines between statements are not
    /// part of the count, so the threshold reads as a statement budget.
    /// </summary>
    public static int CountLines(BlockSyntax block)
    {
        if (block.Statements.Count is 0)
        {
            return 0;
        }

        SourceText text = block.SyntaxTree.GetText();
        int firstLine = text.Lines.GetLinePosition(block.Statements[0].SpanStart).Line;
        int lastLine = text.Lines
            .GetLinePosition(block.Statements[block.Statements.Count - 1].Span.End)
            .Line;
        return lastLine - firstLine + 1;
    }
}

