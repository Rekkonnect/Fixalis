// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class SyncTaskWaitAnalyzerTests
    : BaseDiagnosticTests<SyncTaskWaitAnalyzer>
{
    [Test]
    public async Task SimpleWait()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait()|];
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithCancellationToken()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting(CancellationToken cancellationToken)
                {
                    [|ActualAsync().Wait(cancellationToken)|];
                }
            
                public async Task ActualAsync()
                {
                    await Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task NormalAwaiting()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task ActualAsync()
                {
                    await Task.Delay(1000);
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithTimeout_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait(100)|];
                }
            }
            """);
    }

    [Test]
    public async Task WaitWithTimeSpan_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait(TimeSpan.FromSeconds(1))|];
                }
            }
            """);
    }

    [Test]
    public async Task WaitAll_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    Task.WaitAll(Task.Delay(1000));
                    Task.WaitAny(Task.Delay(1000));
                }
            }
            """);
    }

    [Test]
    public async Task CustomWaitMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Waiter
            {
                public void Wait()
                {
                }
            }

            public class Program
            {
                public void BlockingWaiting()
                {
                    new Waiter().Wait();
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedWait_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting() => [|Task.Delay(1000).Wait()|];
            }
            """);
    }

    [Test]
    public async Task WaitInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    void Local()
                    {
                        [|Task.Delay(1000).Wait()|];
                    }

                    Local();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleWaits_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void BlockingWaiting()
                {
                    [|Task.Delay(1000).Wait()|];
                    [|Task.Run(() => 1).Wait()|];
                }
            }
            """);
    }
}

