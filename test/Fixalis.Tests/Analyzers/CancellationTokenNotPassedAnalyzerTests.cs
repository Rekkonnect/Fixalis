// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CancellationTokenNotPassedAnalyzerTests
    : BaseDiagnosticTests<CancellationTokenNotPassedAnalyzer>
{
    [Test]
    public async Task MethodWithLocalCT_PassesDefault_ReportsDiagnostic()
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
                public void Process(CancellationToken ct)
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task MethodWithFieldCT_PassesDefault_ReportsDiagnostic()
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
                private readonly CancellationToken _ct = CancellationToken.None;

                public void Process()
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NoAccessibleCT_NoDiagnostics()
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
                public void Process()
                {
                    SomeOperation(default);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task PassesCT_NoDiagnostics()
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
                public void Process(CancellationToken ct)
                {
                    SomeOperation(ct);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NoCTParameter_NoDiagnostics()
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
                public void Process(CancellationToken ct)
                {
                    SomeOperation();
                }

                private void SomeOperation()
                {
                }
            }
            """);
    }

    [Test]
    public async Task InstanceMethodWithStaticFieldCT_ReportsDiagnostic()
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
                private static readonly CancellationToken _ct = CancellationToken.None;

                public void Process()
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodWithInstanceFieldCT_NoDiagnostics()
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
                private readonly CancellationToken _ct = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation(default);
                }

                private static void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task PropertyCT_PassesDefault_ReportsDiagnostic()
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
                private CancellationToken Ct { get; } = CancellationToken.None;

                public void Process()
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ObjectCreationWithDefaultCT_ReportsDiagnostic()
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
                private readonly CancellationToken _ct = CancellationToken.None;

                public void Process()
                {
                    _ = new Service([|default|]);
                }
            }

            public class Service
            {
                public Service(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task OptionalCancellationTokenOmitted_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken ct)
                {
                    SomeOperation[|()|];
                }

                private void SomeOperation(CancellationToken ct = default)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ObjectCreationWithoutCTParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _ct = CancellationToken.None;

                public void Process()
                {
                    _ = new Service(1);
                }
            }

            public class Service
            {
                public Service(int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ObjectCreationWithOptionalCTOmitted_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _ct = CancellationToken.None;

                public void Process()
                {
                    _ = new Service[|()|];
                }
            }

            public class Service
            {
                public Service(CancellationToken ct = default)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ObjectCreationWithNonDefaultCT_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _ct = CancellationToken.None;

                public void Process()
                {
                    _ = new Service(CancellationToken.None);
                }
            }

            public class Service
            {
                public Service(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ObjectCreationWithDefaultCTAndNoAccessibleCT_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    _ = new Service(default);
                }
            }

            public class Service
            {
                public Service(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task DefaultCancellationTokenExpression_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken ct)
                {
                    SomeOperation([|default(CancellationToken)|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodWithStaticPropertyCT_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private static CancellationToken Ct => CancellationToken.None;

                public static void Process()
                {
                    SomeOperation([|default|]);
                }

                private static void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodWithInstancePropertyCT_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private CancellationToken Ct { get; } = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation(default);
                }

                private static void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task DefaultPassedInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken ct)
                {
                    Action action = () => SomeOperation([|default|]);
                    action();
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task TypeParameterCreation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process<T>(CancellationToken ct)
                    where T : new()
                {
                    _ = new T();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDefaultPasses_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken ct)
                {
                    SomeOperation([|default|]);
                    SomeOperation([|default(CancellationToken)|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task SingleTokenMemberOnInstance_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process()
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task SingleTokenMemberOnParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationTokenSource source)
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task TwoInstanceTokenMembers_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _first = new();
                private readonly CancellationTokenSource _second = new();

                public void Process()
                {
                    SomeOperation(default);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InstanceWithTwoTokenMembers_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly TokenHolder _holder = new();

                public void Process()
                {
                    SomeOperation(default);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }

            public class TokenHolder
            {
                public CancellationToken First { get; set; }

                public CancellationToken Second { get; set; }
            }
            """);
    }

    [Test]
    public async Task ParameterAndFieldToken_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _ct = CancellationToken.None;

                public void Process(CancellationToken ct)
                {
                    SomeOperation(default);
                }

                private void SomeOperation(CancellationToken ct)
                {
                }
            }
            """);
    }
}

