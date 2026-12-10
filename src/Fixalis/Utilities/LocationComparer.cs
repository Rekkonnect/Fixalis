// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities.General;
using Microsoft.CodeAnalysis;

namespace Fixalis.Utilities;

[ImportedRoseLynnUtility]
public sealed class LocationComparer : IComparer<Location>
{
    public int Compare(Location x, Location y)
    {
        return x.BeginCompare(y)
            .By(static s => s.SourceTree?.FilePath ?? string.Empty)
            .ThenBy(static s => s.SourceSpan)
            .Result
            ;
    }
}

