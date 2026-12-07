// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DynamicCodeCouldBeStaticAnalyzerTests
    : BaseDiagnosticTests<DynamicCodeCouldBeStaticAnalyzer>
{
    [Test]
    public async Task DynamicInvocationOnObject_ReportsDiagnostic()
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
                public void Process(dynamic obj)
                {
                    [|obj.DoSomething()|];
                }
            }
            """);
    }

    [Test]
    public async Task DynamicMemberAccessOnObject_ReportsDiagnostic()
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
                public void Process(dynamic obj)
                {
                    var x = [|obj.Property|];
                }
            }
            """);
    }

    [Test]
    public async Task StaticallyTyped_NoDiagnostics()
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
                public void Process(Program obj)
                {
                    obj.DoSomething();
                }

                public void DoSomething() { }
            }
            """);
    }

    [Test]
    public async Task DynamicLocalInvocation_ReportsDiagnostic()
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
                public void Process(dynamic obj)
                {
                    dynamic local = obj;
                    [|local.DoSomething()|];
                }
            }
            """);
    }

    [Test]
    public async Task DynamicReturnedMemberAccess_ReportsDiagnostic()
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
                    var value = [|GetDynamic().Property|];
                }

                public dynamic GetDynamic() => new object();
            }
            """);
    }

    [Test]
    public async Task DynamicInLocalFunction_ReportsDiagnostic()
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
                public void Process(dynamic obj)
                {
                    void Local()
                    {
                        [|obj.DoSomething()|];
                    }

                    Local();
                }
            }
            """);
    }

    [Test]
    public async Task DynamicInLambda_ReportsDiagnostic()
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
                public void Process(dynamic obj)
                {
                    Action action = () => [|obj.DoSomething()|];
                    action();
                }
            }
            """);
    }

    [Test]
    public async Task DynamicParameterOnly_NoDiagnostics()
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
                public void Process(dynamic value)
                {
                    Console.WriteLine("no dynamic operations");
                }
            }
            """);
    }

    [Test]
    public async Task DynamicLocalAssignment_NoDiagnostics()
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
                    dynamic value = 1;
                    _ = value;
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDynamicOperations_ReportsDiagnostics()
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
                public void Process(dynamic obj)
                {
                    [|obj.DoSomething()|];
                    var value = [|obj.Property|];
                }
            }
            """);
    }
}

