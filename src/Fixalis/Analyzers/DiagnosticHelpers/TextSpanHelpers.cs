// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis.Text;

namespace Fixalis.Analyzers.DiagnosticHelpers;

[ImportedRoseLynnUtility]
public static class TextSpanHelpers
{
    public static TextSpan FromBounds(TextSpan left, TextSpan right)
    {
        FixalisAssert.True(left.Start <= right.Start);

        var start = left.Start;
        var end = right.End;
        return TextSpan.FromBounds(start, end);
    }
}

