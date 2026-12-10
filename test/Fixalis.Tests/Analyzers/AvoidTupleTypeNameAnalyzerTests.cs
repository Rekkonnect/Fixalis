// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class AvoidTupleTypeNameAnalyzerTests
    : BaseDiagnosticTests<AvoidTupleTypeNameAnalyzer>
{
    [Test]
    public async Task ValueTupleType_ReportsDiagnostic()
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
                public [|ValueTuple|]<int, int> GetValues()
                {
                    return (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task TupleType_ReportsDiagnostic()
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
                public [|Tuple|]<int, int> GetValues()
                {
                    return new [|Tuple|]<int, int>(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task TupleSyntax_NoDiagnostics()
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
                public (int, int) GetValues()
                {
                    return (1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task OtherGenericType_NoDiagnostics()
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
                public List<int> GetValues()
                {
                    return new List<int>();
                }
            }
            """);
    }

    [Test]
    public async Task SystemQualifiedTupleType_ReportsDiagnostic()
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
                public System.[|Tuple|]<int, int> GetValues()
                {
                    return null!;
                }
            }
            """);
    }

    [Test]
    public async Task NestedGenericTupleType_ReportsDiagnostic()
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
                public List<[|ValueTuple|]<int, int>> GetValues()
                {
                    return new();
                }
            }
            """);
    }

    [Test]
    public async Task AliasedTupleType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using Pair = System.[|Tuple|]<int, int>;

            namespace Example;

            public class Program
            {
                public Pair GetValues()
                {
                    return new Pair(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task ArrayOfTupleType_ReportsDiagnostic()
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
                public [|ValueTuple|]<int, int>[] GetValues()
                {
                    return [];
                }
            }
            """);
    }

    [Test]
    public async Task GenericMethodInvocation_NoDiagnostics()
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
                    Create<int>();
                }

                private void Create<T>()
                {
                }
            }
            """);
    }

    [Test]
    public async Task CustomTupleNamedType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Other
            {
                public class Tuple<T1, T2>
                {
                }
            }

            namespace Example
            {
                public class Program
                {
                    public Other.Tuple<int, int> GetValues()
                    {
                        return new Other.Tuple<int, int>();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleTupleTypeNames_ReportsDiagnostics()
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
                public [|Tuple|]<int, int> First = new(1, 2);
                public [|ValueTuple|]<int, int> Second = (1, 2);
            }
            """);
    }
}

