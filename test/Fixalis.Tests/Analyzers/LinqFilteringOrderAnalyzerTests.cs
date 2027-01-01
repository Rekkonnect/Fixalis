// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class LinqFilteringOrderAnalyzerTests
    : BaseDiagnosticTests<LinqFilteringOrderAnalyzer>
{
    [Test]
    public async Task Linq_OrderByThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.OrderBy(x => x).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_OrderByDescendingThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.OrderByDescending(x => x).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_ThenByThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.OrderBy(x => x).ThenBy(x => x).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_ThenByDescendingThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.OrderBy(x => x).ThenByDescending(x => x).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_SelectThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.Select(x => x * 2).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_GroupByThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.GroupBy(x => x).Where(group => group.Count() > 1)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_DistinctThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.Distinct().Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_ReverseThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.Reverse().Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_SkipWhileThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.SkipWhile(x => x < 0).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_TakeWhileThenWhere_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.TakeWhile(x => x < 10).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_WhereBeforeOrderBy_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = values.Where(x => x > 0).OrderBy(x => x);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_QueryableOrderByThenWhere_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IQueryable<int> values)
                {
                    var result = values.OrderBy(x => x).Where(x => x > 0);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_QueryableSelectThenWhere_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IQueryable<int> values)
                {
                    var result = values.Select(x => x * 2).Where(x => x > 0);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_WhereOnPlainSequence_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = values.Where(x => x > 0);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_CustomWhere_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public sealed class Filter
            {
                public Filter Where(Func<int, bool> predicate) => this;
            }

            public class Program
            {
                public void Process()
                {
                    var result = new Filter().Where(x => x > 0);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_CustomFluentOrderByThenWhere_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public sealed class Query
            {
                public Query OrderBy(Func<int, int> selector) => this;

                public Query Where(Func<int, bool> predicate) => this;
            }

            public class Program
            {
                public void Process()
                {
                    var result = new Query().OrderBy(x => x).Where(x => x > 0);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_CustomExtensionOrderByThenWhere_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public sealed class Source : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator()
                    => Enumerable.Empty<int>().GetEnumerator();

                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }

            public static class SourceExtensions
            {
                public static Source OrderBy(this Source source, Func<int, int> selector)
                    => source;
            }

            public class Program
            {
                public void Process()
                {
                    var result = new Source().OrderBy(x => x).Where(x => x > 0);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_StaticWhereInvocation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = Enumerable.Where(
                        Enumerable.OrderBy(values, x => x),
                        x => x > 0);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_QuerySyntaxWhereBeforeOrderBy_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = from value in values
                                 where value > 0
                                 orderby value
                                 select value;
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_NestedLambdaChain_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Func<IEnumerable<int>, IEnumerable<int>> query =
                        source => [|source.Reverse().Where(x => x > 0)|];
                    _ = query;
                }
            }
            """);
    }

    [Test]
    public async Task Linq_MultipleChains_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var first = [|values.OrderBy(x => x).Where(x => x > 0)|];
                    var second = [|values.Distinct().Where(x => x > 0)|];
                    _ = first;
                    _ = second;
                }
            }
            """);
    }
}

