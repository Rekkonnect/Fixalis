// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class MultipleEnumerationAnalyzerTests
    : BaseDiagnosticTests<MultipleEnumerationAnalyzer>
{
    [Test]
    public async Task ParameterEnumeratedTwice_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int CountItems(IEnumerable<int> items)
                {
                    foreach (var item in items)
                    {
                    }

                    return [|items|].Count();
                }
            }
            """);
    }

    [Test]
    public async Task LocalEnumeratedTwice_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int CountItems()
                {
                    IEnumerable<int> items = GetItems();

                    foreach (var item in items)
                    {
                    }

                    return Enumerable.Count([|items|]);
                }

                private static IEnumerable<int> GetItems()
                {
                    return Enumerable.Empty<int>();
                }
            }
            """);
    }

    [Test]
    public async Task EnumeratedOnce_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> items)
                {
                    foreach (var item in items)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task PassedToMethodAndEnumeratedOnce_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> items)
                {
                    Consume(items);

                    foreach (var item in items)
                    {
                    }
                }

                private static void Consume(object value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ListEnumeratedTwice_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(List<int> items)
                {
                    foreach (var item in items)
                    {
                    }

                    var evens = items.Where(item => item % 2 == 0).ToList();
                }
            }
            """);
    }

    [Test]
    public async Task ArrayEnumeratedTwice_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(int[] items)
                {
                    foreach (var item in items)
                    {
                    }

                    return items.Sum();
                }
            }
            """);
    }

    [Test]
    public async Task NonEnumerableParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Process(int value)
                {
                    return value + value;
                }
            }
            """);
    }

    [Test]
    public async Task BranchLocalEnumeratedOnce_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(bool first)
                {
                    if (first)
                    {
                        IEnumerable<int> items = GetItems();
                        foreach (var item in items)
                        {
                        }
                    }
                    else
                    {
                        IEnumerable<int> items = GetItems();
                        foreach (var item in items)
                        {
                        }
                    }
                }

                private static IEnumerable<int> GetItems()
                {
                    return Enumerable.Empty<int>();
                }
            }
            """);
    }

    [Test]
    public async Task AbstractMethodWithoutBody_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public abstract class Program
            {
                public abstract void Process(IEnumerable<int> items);
            }
            """);
    }

    [Test]
    public async Task GetEnumeratorAndForEach_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> items)
                {
                    foreach (var item in items)
                    {
                    }

                    using var enumerator = [|items|].GetEnumerator();
                }
            }
            """);
    }

    [Test]
    public async Task ConstructorParameterEnumeratedTwice_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public Program(IEnumerable<int> items)
                {
                    foreach (var item in items)
                    {
                    }

                    _ = [|items|].Count();
                }
            }
            """);
    }

    [Test]
    public async Task NullableParameterEnumeratedTwice_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int>? items)
                {
                    if (items is null)
                    {
                        return;
                    }

                    foreach (var item in items)
                    {
                    }

                    _ = [|items|].Count();
                }
            }
            """);
    }

    [Test]
    public async Task NonGenericEnumerableEnumeratedTwice_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable items)
                {
                    foreach (var item in items)
                    {
                    }

                    var enumerator = [|items|].GetEnumerator();
                }
            }
            """);
    }

    [Test]
    public async Task QueryAndCount_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int CountItems(IEnumerable<int> items)
                {
                    var doubled = (from item in items select item * 2).ToList();
                    return [|items|].Count();
                }
            }
            """);
    }

    [Test]
    public async Task LocalFunctionParameterEnumeratedTwice_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process()
                {
                    return CountCore(GetItems());

                    static int CountCore(IEnumerable<int> items)
                    {
                        foreach (var item in items)
                        {
                        }

                        return [|items|].Count();
                    }
                }

                private static IEnumerable<int> GetItems()
                {
                    return Enumerable.Empty<int>();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleCandidates_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int CountItems(
                    IEnumerable<int> first,
                    IEnumerable<int> second)
                {
                    foreach (var item in first)
                    {
                    }

                    _ = [|first|].Count();

                    foreach (var item in second)
                    {
                    }

                    _ = [|second|].ToList();

                    return 0;
                }
            }
            """);
    }
}

