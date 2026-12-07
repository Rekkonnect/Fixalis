// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis.FindSymbols;

namespace Fixalis.Utilities;

public sealed class ReferenceLocationComparer : IComparer<ReferenceLocation>
{
    public int Compare(ReferenceLocation x, ReferenceLocation y)
    {
        return Singleton<LocationComparer>.Instance.Compare(x.Location, y.Location);
    }
}

