// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AvoidTuplesAnalyzerTests
    : BaseDiagnosticTests<AvoidTuplesAnalyzer>
{
    [Test]
    public async Task TupleReturnType_ReportsDiagnostic()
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
    public async Task TupleParameter_ReportsDiagnostic()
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
                public void Process((int x, int y) [|values|])
                {
                    Console.WriteLine(values.x);
                }
            }
            """);
    }

    [Test]
    public async Task TupleLocal_ReportsDiagnostic()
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
                    var values = [|(1, 2)|];
                    Console.WriteLine(values.Item1);
                }
            }
            """);
    }

    [Test]
    public async Task NamedTupleField_ReportsDiagnostic()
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
                public (int x, int y) [|GetValues|]()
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
    public async Task TupleProperty_ReportsDiagnostic()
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
                public (int, int) [|Values|] { [|get|]; set; }
            }
            """);
    }

    [Test]
    public async Task TupleField_ReportsDiagnostic()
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
                public (int, int) [|Values|] = (1, 2);
            }
            """);
    }

    [Test]
    public async Task NamedTupleInAssignment_ReportsDiagnostic()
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
                    (int a, int b) values = [|(1, 2)|];
                    Console.WriteLine(values.a);
                }
            }
            """);
    }

    [Test]
    public async Task NestedTuple_ReportsDiagnostic()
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
                public ((int, int), int) [|GetValues|]()
                {
                    return ((1, 2), 3);
                }
            }
            """);
    }

    [Test]
    public async Task TupleInLocalFunction_NoDiagnostics()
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
                    (int, int) GetValues() => (1, 2);
                    Console.WriteLine(GetValues());
                }
            }
            """);
    }

    [Test]
    public async Task TupleInLambda_NoDiagnostics()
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
                    Func<(int, int)> factory = () => (1, 2);
                    Console.WriteLine(factory());
                }
            }
            """);
    }

    [Test]
    public async Task TupleInCollection_NoDiagnostics()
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
                    var values = new List<(int, int)>();
                    Console.WriteLine(values.Count);
                }
            }
            """);
    }

    [Test]
    public async Task TupleInGenericTypeArgument_NoDiagnostics()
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
                    Dictionary<int, (int, int)> values = new();
                    Console.WriteLine(values.Count);
                }
            }
            """);
    }

    [Test]
    public async Task TupleArray_NoDiagnostics()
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
                    (int, int)[] values = new (int, int)[0];
                    Console.WriteLine(values.Length);
                }
            }
            """);
    }

    [Test]
    public async Task TupleLocalWithoutInitializer_NoDiagnostics()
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
                    (int, int) values;
                    values = (1, 2);
                    Console.WriteLine(values.Item1);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleTuples_ReportsDiagnostics()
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

                public void Process((int x, int y) [|values|])
                {
                    var pair = [|(1, 2)|];
                    Console.WriteLine(values.x + pair.Item1);
                }
            }
            """);
    }
}

