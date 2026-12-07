// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class PreferNameofForReflectionAnalyzerTests
    : BaseDiagnosticTests<PreferNameofForReflectionAnalyzer>
{
    [Test]
    public async Task GetMethodWithPublicBindingFlags_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Reflection;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    [|type.GetMethod("Test", BindingFlags.Public | BindingFlags.Static)|];
                }
            }
            """);
    }

    [Test]
    public async Task GetPropertyWithPublicBindingFlags_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Reflection;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    [|type.GetProperty("Name", BindingFlags.Public | BindingFlags.Instance)|];
                }
            }
            """);
    }

    [Test]
    public async Task GetMethodWithNonPublicBindingFlags_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Reflection;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    type.GetMethod("Test", BindingFlags.NonPublic | BindingFlags.Static);
                }
            }
            """);
    }

    [Test]
    public async Task GetMethodWithVariable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Reflection;

            namespace Example;

            public class Program
            {
                public void Process(Type type, string name)
                {
                    type.GetMethod(name, BindingFlags.Public | BindingFlags.Static);
                }
            }
            """);
    }

    [Test]
    public async Task GetMethodWithoutBindingFlags_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    [|type.GetMethod("Test")|];
                }
            }
            """);
    }

    [Test]
    public async Task GetFieldWithPublicBindingFlags_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Reflection;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    [|type.GetField("Value", BindingFlags.Public | BindingFlags.Instance)|];
                }
            }
            """);
    }

    [Test]
    public async Task GetEventWithPublicBindingFlags_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Reflection;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    [|type.GetEvent("Changed", BindingFlags.Public | BindingFlags.Instance)|];
                }
            }
            """);
    }

    [Test]
    public async Task GetMethodWithNullName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable disable
            using System;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    type.GetMethod(null);
                }
            }
            """);
    }

    [Test]
    public async Task GetMethodWithEmptyName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    type.GetMethod("");
                }
            }
            """);
    }

    [Test]
    public async Task GetMethodWithNameof_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Reflection;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    type.GetMethod(nameof(Process), BindingFlags.Public | BindingFlags.Instance);
                }
            }
            """);
    }

    [Test]
    public async Task GetMethodInNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public void Process(Type type)
                    {
                        [|type.GetMethod("Test")|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleReflectionCalls_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(Type type)
                {
                    [|type.GetMethod("First")|];
                    [|type.GetProperty("Second")|];
                }
            }
            """);
    }
}

