// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Analyzers.DiagnosticHelpers;

[ImportedRoseLynnUtility]
public static class LocationHelpers
{
    public static Location FromBounds(Location left, Location right)
    {
        FixalisAssert.NotNull(left.SourceTree);
        FixalisAssert.NotNull(right.SourceTree);
        FixalisAssert.True(left.SourceTree == right.SourceTree);
        FixalisAssert.True(left.SourceSpan.Start <= right.SourceSpan.Start);

        var span = TextSpanHelpers.FromBounds(left.SourceSpan, right.SourceSpan);
        return Location.Create(left.SourceTree, span);
    }

    public static Location FromNodeBounds(SyntaxNodeOrToken left, SyntaxNodeOrToken right)
    {
        var leftLocation = left.GetLocation()!;
        var rightLocation = right.GetLocation()!;
        return FromBounds(leftLocation, rightLocation);
    }
}

