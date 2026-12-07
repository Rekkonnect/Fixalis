// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class InvalidBindingFlagsAnalyzerTests
    : BaseDiagnosticTests<InvalidBindingFlagsAnalyzer>
{
    [Test]
    public async Task PublicStatic_NoDiagnostics()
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
                    type.GetMethod("Test", BindingFlags.Public | BindingFlags.Static);
                }
            }
            """);
    }

    [Test]
    public async Task PublicOnly_ReportsDiagnostic()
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
                    [|type.GetMethod("Test", BindingFlags.Public)|];
                }
            }
            """);
    }

    [Test]
    public async Task StaticOnly_ReportsDiagnostic()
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
                    [|type.GetMethod("Test", BindingFlags.Static)|];
                }
            }
            """);
    }

    [Test]
    public async Task NoBindingFlags_ReportsDiagnostic()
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
                    [|type.GetMethod("Test")|];
                }
            }
            """);
    }

    [Test]
    public async Task PublicInstance_NoDiagnostics()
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
                    type.GetMethod("Test", BindingFlags.Public | BindingFlags.Instance);
                }
            }
            """);
    }

    [Test]
    public async Task NonPublicStatic_NoDiagnostics()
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
    public async Task DefaultFlags_ReportsDiagnostic()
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
                    [|type.GetMethod("Test", BindingFlags.Default)|];
                }
            }
            """);
    }

    [Test]
    public async Task VariableFlags_NoDiagnostics()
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
                    var flags = BindingFlags.Public | BindingFlags.Static;
                    type.GetMethod("Test", flags);
                }
            }
            """);
    }

    [Test]
    public async Task GetPropertyInvalidFlags_ReportsDiagnostic()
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
                    [|type.GetProperty("Test", BindingFlags.Public)|];
                }
            }
            """);
    }

    [Test]
    public async Task GetFieldInvalidFlags_ReportsDiagnostic()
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
                    [|type.GetField("Test", BindingFlags.Static)|];
                }
            }
            """);
    }

    [Test]
    public async Task GetEventInvalidFlags_ReportsDiagnostic()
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
                    [|type.GetEvent("Test", BindingFlags.Public)|];
                }
            }
            """);
    }

    [Test]
    public async Task GetMemberInvalidFlags_ReportsDiagnostic()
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
                    [|type.GetMember("Test", BindingFlags.Static)|];
                }
            }
            """);
    }

    [Test]
    public async Task UnrelatedMethodWithSameName_NoDiagnostics()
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

            public class Helper
            {
                public void GetMethod(string name, BindingFlags flags)
                {
                }
            }

            public class Program
            {
                public void Process()
                {
                    new Helper().GetMethod("Test", BindingFlags.Public);
                }
            }
            """);
    }

    [Test]
    public async Task GetConstructor_NoDiagnostics()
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
                    type.GetConstructor(
                        BindingFlags.Public | BindingFlags.Instance,
                        null,
                        Type.EmptyTypes,
                        null);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleInvalidCalls_ReportsDiagnostics()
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
                    [|type.GetMethod("Test", BindingFlags.Public)|];
                    [|type.GetProperty("Test", BindingFlags.Static)|];
                }
            }
            """);
    }
}

