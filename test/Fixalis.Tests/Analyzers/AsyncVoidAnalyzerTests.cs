// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AsyncVoidAnalyzerTests
    : BaseDiagnosticTests<AsyncVoidAnalyzer>
{
    [Test]
    public async Task AsyncVoidMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async void [|Process|]()
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncVoidMethod_InNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public class Nested
                {
                    public async void [|Process|]()
                    {
                        await Task.Delay(1);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task AsyncTaskMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task Process()
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task SyncVoidMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                }
            }
            """);
    }

    [Test]
    public async Task AsyncVoidEventHandler_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Wire(EventHandler handler)
                {
                    handler += ProcessAsync;
                }

                public async void ProcessAsync(object sender, EventArgs e)
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncVoidEventHandlerWithDerivedEventArgs_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public class DerivedEventArgs : EventArgs
                {
                }

                public void Wire(EventHandler<DerivedEventArgs> handler)
                {
                    handler += ProcessAsync;
                }

                public async void ProcessAsync(object sender, DerivedEventArgs e)
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncVoidOverride_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public abstract class Base
            {
                public abstract void Process();
            }

            public class Program : Base
            {
                public override async void Process()
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncVoidSingleParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async void [|Process|](object sender)
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncVoidThreeParameters_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async void [|Process|](object sender, EventArgs e, int extra)
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task AsyncVoidEventHandlerWithNonObjectFirstParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async void [|Process|](string sender, EventArgs e)
                {
                    await Task.Delay(1);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleAsyncVoidMethods_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async void [|First|]()
                {
                    await Task.Delay(1);
                }

                public async void [|Second|]()
                {
                    await Task.Delay(1);
                }
            }
            """);
    }
}

