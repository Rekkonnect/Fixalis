// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Utilities;

[ImportedGaryonUtility]
public readonly struct NoOpDisposableBlock : IDisposable
{
    // Do nothing
    void IDisposable.Dispose() { }
}

