// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Core.Utilities.General;

[ImportedGaryonUtility]
public static class CancellationTokenExtensions
{
    extension(CancellationToken cancellationToken)
    {
        public CancellationTokenSource CreateLinked(CancellationToken other)
        {
            return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, other);
        }

        public CancellationTokenSource CreateLinked(params IEnumerable<CancellationToken> other)
        {
            return CancellationTokenSource.CreateLinkedTokenSource([cancellationToken, .. other]);
        }

        public async ValueTask YieldCancellable()
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}

