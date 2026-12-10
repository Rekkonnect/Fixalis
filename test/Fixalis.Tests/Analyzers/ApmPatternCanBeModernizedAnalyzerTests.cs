// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ApmPatternCanBeModernizedAnalyzerTests
    : BaseDiagnosticTests<ApmPatternCanBeModernizedAnalyzer>
{
    [Test]
    public async Task CustomDelegateBeginInvoke_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public delegate void WorkCompleted(int value);

            public class Program
            {
                public void Run(WorkCompleted callback)
                {
                    [|callback.BeginInvoke(42, null, null)|];
                }
            }
            """);
    }

    [Test]
    public async Task ActionBeginInvoke_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(Action callback)
                {
                    [|callback.BeginInvoke(null, null)|];
                }
            }
            """);
    }

    [Test]
    public async Task CustomDelegateEndInvoke_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public delegate int WorkCompleted(int value);

            public class Program
            {
                public void Run(WorkCompleted callback)
                {
                    [|callback.EndInvoke(null)|];
                }
            }
            """);
    }

    [Test]
    public async Task NonDelegateBeginInvoke_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Invoker
            {
                public void BeginInvoke(int value, AsyncCallback callback, object state)
                {
                }
            }

            public class Program
            {
                public void Run(Invoker invoker)
                {
                    invoker.BeginInvoke(42, null, null);
                }
            }
            """);
    }

    [Test]
    public async Task DelegateInvoke_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public delegate void WorkCompleted(int value);

            public class Program
            {
                public void Run(WorkCompleted callback)
                {
                    callback.Invoke(42);
                }
            }
            """);
    }

    [Test]
    public async Task BeginInvokeInsideLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public delegate void WorkCompleted(int value);

            public class Program
            {
                public void Run(WorkCompleted callback)
                {
                    Action action = () => [|callback.BeginInvoke(42, null, null)|];
                    action();
                }
            }
            """);
    }

    [Test]
    public async Task TwoBeginInvokeCalls_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public delegate void WorkCompleted(int value);

            public class Program
            {
                public void Run(WorkCompleted callback)
                {
                    var first = [|callback.BeginInvoke(1, null, null)|];
                    var second = [|callback.BeginInvoke(2, null, null)|];
                }
            }
            """);
    }

    [Test]
    public async Task CustomApmPair_Begin_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class ApmOperations
            {
                public IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
                {
                    return null!;
                }

                public int EndRead(IAsyncResult result)
                {
                    return 0;
                }
            }

            public class Program
            {
                public void Run(ApmOperations operations)
                {
                    [|operations.BeginRead(new byte[1], 0, 1, null, null)|];
                }
            }
            """);
    }

    [Test]
    public async Task CustomApmPair_End_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class ApmOperations
            {
                public IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
                {
                    return null!;
                }

                public int EndRead(IAsyncResult result)
                {
                    return 0;
                }
            }

            public class Program
            {
                public void Run(ApmOperations operations, IAsyncResult result)
                {
                    [|operations.EndRead(result)|];
                }
            }
            """);
    }

    [Test]
    public async Task NonApmBeginEndPair_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class TransactionOperations
            {
                public object BeginTransaction()
                {
                    return new object();
                }

                public void EndTransaction(object transaction)
                {
                }
            }

            public class Program
            {
                public void Run(TransactionOperations operations)
                {
                    var transaction = operations.BeginTransaction();
                    operations.EndTransaction(transaction);
                }
            }
            """);
    }

    [Test]
    public async Task BeginWithoutMatchingEnd_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class ApmOperations
            {
                public IAsyncResult BeginRead(byte[] buffer)
                {
                    return null!;
                }
            }

            public class Program
            {
                public void Run(ApmOperations operations)
                {
                    operations.BeginRead(new byte[1]);
                }
            }
            """);
    }

    [Test]
    public async Task EndWithoutMatchingBegin_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class ApmOperations
            {
                public int EndRead(IAsyncResult result)
                {
                    return 0;
                }
            }

            public class Program
            {
                public void Run(ApmOperations operations, IAsyncResult result)
                {
                    operations.EndRead(result);
                }
            }
            """);
    }
}

