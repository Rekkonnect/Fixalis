// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class PreferNamedTupleFieldsAnalyzerTests
    : BaseDiagnosticTests<PreferNamedTupleFieldsAnalyzer>
{
    [Test]
    public async Task UnnamedTupleFields_ReportsDiagnostic()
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
                public (int, int) [|GetValues|]()
                {
                    return (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task NamedTupleFields_NoDiagnostics()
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
                public (int x, int y) GetValues()
                {
                    return (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task MixedNamedFields_ReportsDiagnostic()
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
                public (int x, int) [|GetValues|]()
                {
                    return (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task NoTuple_NoDiagnostics()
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
                public int GetValue()
                {
                    return 42;
                }
            }
            """);
    }

    [Test]
    public async Task PropertyWithUnnamedTuple_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int, int) [|Values|] { set { } }
            }
            """);
    }

    [Test]
    public async Task FieldWithUnnamedTuple_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int, int) [|Values|];
            }
            """);
    }

    [Test]
    public async Task ParameterWithUnnamedTuple_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process((int, int) [|value|])
                {
                }
            }
            """);
    }

    [Test]
    public async Task NestedTypeMemberWithUnnamedTuple_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public (int, int) [|GetValues|]()
                    {
                        return (1, 2);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NestedUnnamedTuple_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public ((int x, int y), (int z, int w)) [|GetValues|]()
                {
                    return ((1, 2), (3, 4));
                }
            }
            """);
    }

    [Test]
    public async Task GenericTupleType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public List<(int, int)> GetValues()
                {
                    return [];
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnnamedTuples_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int, int) [|GetValues|]()
                {
                    return (1, 2);
                }

                public (string, string) [|GetNames|]()
                {
                    return ("a", "b");
                }
            }
            """);
    }
}

