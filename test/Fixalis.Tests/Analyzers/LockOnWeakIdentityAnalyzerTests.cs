// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class LockOnWeakIdentityAnalyzerTests
    : BaseDiagnosticTests<LockOnWeakIdentityAnalyzer>
{
    [Test]
    public async Task LockThis_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    lock ([|this|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockTypeOf_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    lock ([|typeof(Program)|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockStringLiteral_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    lock ([|"global-sync"|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockPublicField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public readonly object SyncRoot = new();

                public void Run()
                {
                    lock ([|SyncRoot|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockPublicProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public object SyncRoot { get; } = new();

                public void Run()
                {
                    lock ([|SyncRoot|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockProtectedField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                protected readonly object SyncRoot = new();
            }

            public class Derived : Base
            {
                public void Run()
                {
                    lock ([|SyncRoot|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockPrivateField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                private readonly object _syncRoot = new();

                public void Run()
                {
                    lock (_syncRoot)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockLocalObject_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    object syncRoot = new();
                    lock (syncRoot)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockMethodResult_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                private readonly object _syncRoot = new();

                private object GetSyncRoot() => _syncRoot;

                public void Run()
                {
                    lock (GetSyncRoot())
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LockThisInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Local()
                    {
                        lock ([|this|])
                        {
                        }
                    }

                    Local();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleWeakIdentities_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public readonly object SyncRoot = new();

                public void Run()
                {
                    lock ([|this|])
                    {
                    }

                    lock ([|"shared"|])
                    {
                    }

                    lock ([|SyncRoot|])
                    {
                    }
                }
            }
            """);
    }
}

