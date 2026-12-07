// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnnecessaryListAllocationAnalyzerTests
    : BaseDiagnosticTests<UnnecessaryListAllocationAnalyzer>
{
    [Test]
    public async Task EmptyListAllocation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public List<int> Create()
                {
                    return [|new List<int>()|];
                }
            }
            """);
    }

    [Test]
    public async Task TargetTypedListAllocation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public List<string> Create()
                {
                    List<string> names = [|new()|];
                    return names;
                }
            }
            """);
    }

    [Test]
    public async Task ListAllocationWithCapacity_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public List<int> Create()
                {
                    return new List<int>(16);
                }
            }
            """);
    }

    [Test]
    public async Task ListAllocationWithInitializer_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public List<int> Create()
                {
                    return new List<int> { 1, 2, 3 };
                }
            }
            """);
    }

    [Test]
    public async Task ListAllocationWithEmptyInitializer_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public List<int> Create()
                {
                    return new List<int> { };
                }
            }
            """);
    }

    [Test]
    public async Task ListCopyAllocation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public List<int> Copy(List<int> source)
                {
                    return new List<int>(source);
                }
            }
            """);
    }

    [Test]
    public async Task OtherGenericCollection_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Create()
                {
                    var set = new HashSet<int>();
                    var dictionary = new Dictionary<int, string>();
                    var linked = new LinkedList<int>();
                    Console.WriteLine(set.Count + dictionary.Count + linked.Count);
                }
            }
            """);
    }

    [Test]
    public async Task NonGenericList_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;

            namespace Example;

            public class Program
            {
                public ArrayList Create()
                {
                    return new ArrayList();
                }
            }
            """);
    }

    [Test]
    public async Task TypeParameterCreation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public T Create<T>()
                    where T : new()
                {
                    return new();
                }
            }
            """);
    }

    [Test]
    public async Task ArrayCreation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int[] Create()
                {
                    return new int[0];
                }
            }
            """);
    }

    [Test]
    public async Task ListAllocationInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Outer()
                {
                    void Local()
                    {
                        var values = [|new List<int>()|];
                        Console.WriteLine(values.Count);
                    }

                    Local();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleListAllocations_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Create()
                {
                    var numbers = [|new List<int>()|];
                    var names = [|new List<string>()|];
                    Console.WriteLine(numbers.Count + names.Count);
                }
            }
            """);
    }
}

