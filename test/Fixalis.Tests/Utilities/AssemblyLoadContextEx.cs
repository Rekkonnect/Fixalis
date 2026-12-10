// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core;
using System.Runtime.Loader;

namespace Fixalis.Tests.Utilities;

[GaryonUtility]
public static class AssemblyLoadContextEx
{
    public static IDisposable CreateDisposableContext(out AssemblyLoadContext context)
    {
        context = new AssemblyLoadContext(null, true);
        return new DisposableContext(context);
    }

    private sealed record DisposableContext(AssemblyLoadContext Context)
        : IDisposable
    {
        public void Dispose()
        {
            Context.Unload();
        }
    }
}

