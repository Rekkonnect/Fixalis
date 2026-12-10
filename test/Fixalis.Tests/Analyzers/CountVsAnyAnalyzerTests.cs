// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CountVsAnyAnalyzerTests
    : BaseDiagnosticTests<CountVsAnyAnalyzer>
{
    [Test]
    public async Task CountGreaterThanZero_Array_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(int[] values)
                {
                    return [|values.Count() > 0|];
                }
            }
            """);
    }

    [Test]
    public async Task CountNotEqualsZero_Array_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(int[] values)
                {
                    return [|values.Count() != 0|];
                }
            }
            """);
    }

    [Test]
    public async Task CountEqualsZero_Array_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(int[] values)
                {
                    return [|values.Count() == 0|];
                }
            }
            """);
    }

    [Test]
    public async Task CountGreaterThanOrEqualToOne_Array_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(int[] values)
                {
                    return [|values.Count() >= 1|];
                }
            }
            """);
    }

    [Test]
    public async Task CountGreaterThanZero_List_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(List<int> values)
                {
                    return [|values.Count() > 0|];
                }
            }
            """);
    }

    [Test]
    public async Task CountGreaterThanZero_Collection_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(ICollection<int> values)
                {
                    return [|values.Count() > 0|];
                }
            }
            """);
    }

    [Test]
    public async Task CountEqualsZero_List_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(List<int> values)
                {
                    return [|values.Count() == 0|];
                }
            }
            """);
    }

    [Test]
    public async Task CountGreaterThanZero_Enumerable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(IEnumerable<int> values)
                {
                    return values.Count() > 0;
                }
            }
            """);
    }

    [Test]
    public async Task CountGreaterThanOne_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasMany(int[] values)
                {
                    return values.Count() > 1;
                }
            }
            """);
    }

    [Test]
    public async Task Any_ReportsNoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(int[] values)
                {
                    return values.Any();
                }
            }
            """);
    }

    [Test]
    public async Task CountProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public bool HasItems(List<int> values)
                {
                    return values.Count > 0;
                }
            }
            """);
    }

    [Test]
    public async Task CountEqualsZero_Array_ReportsDiagnostic_InLocalFunction()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(int[] values)
                {
                    bool Local()
                    {
                        return [|values.Count() == 0|];
                    }

                    _ = Local();
                }
            }
            """);
    }

    [Test]
    public async Task CountEqualsZero_IQueryable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(IQueryable<int> values)
                {
                    return values.Count() == 0;
                }
            }
            """);
    }

    [Test]
    public async Task CountEqualsZero_Array_ReversedOperands_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(int[] values)
                {
                    return [|0 == values.Count()|];
                }
            }
            """);
    }

    [Test]
    public async Task CountGreaterThanOrEqualOne_Array_NotReversed_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasItems(int[] values)
                {
                    return [|values.Count() >= 1|];
                }
            }
            """);
    }

    [Test]
    public async Task CountLessThanOne_Array_NotReversed_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(int[] values)
                {
                    return [|values.Count() < 1|];
                }
            }
            """);
    }

    [Test]
    public async Task CountLessThanOrEqualZero_Array_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(int[] values)
                {
                    return [|values.Count() <= 0|];
                }
            }
            """);
    }

    [Test]
    public async Task CountLessThanOne_Array_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(int[] values)
                {
                    return [|values.Count() < 1|];
                }
            }
            """);
    }

    [Test]
    public async Task CountLessThanZero_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsImpossible(int[] values)
                {
                    return values.Count() < 0;
                }
            }
            """);
    }

    [Test]
    public async Task CountOnEnumerableWithValueComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool HasTwo(IEnumerable<int> values)
                {
                    return values.Count() == 2;
                }
            }
            """);
    }

    [Test]
    public async Task CountOnNonCollection_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool IsEmpty(IRawCount values)
                {
                    return values.Count() > 0;
                }
            }

            public interface IRawCount
            {
                int Count();
            }
            """);
    }

    [Test]
    public async Task CountGreaterThanZero_Array_MultipleInOneDocument_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public bool A(int[] first) => [|first.Count() > 0|];

                public bool B(int[] second) => [|second.Count() > 0|];
            }
            """);
    }

    [Test]
    public async Task MultipleCountComparisons_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(int[] first, List<int> second)
                {
                    _ = [|first.Count() > 0|];
                    _ = [|second.Count() != 0|];
                }
            }
            """);
    }
}

