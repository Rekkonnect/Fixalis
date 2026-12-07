// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class NonTrivialPropertyAnalyzerTests
    : BaseDiagnosticTests<NonTrivialPropertyAnalyzer>
{
    [Test]
    public async Task Invoke01()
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
                public int GetSomething
                {
                    get
                    {
                        Task.[|Run(() => { })|];
                        return 1;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Invoke02()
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
                public int GetSomething
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        values.[|ToString()|];
                        return 1;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Invoke03()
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
                public int GetSomething
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        return values.[|ToList()|].Count;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Invoke04()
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
                public int GetSomething
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        return values.[|ToHashSet()|].[|ToList()|].Count;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ForEach01()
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
                public int GetSomething
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        int count = 0;
                        [|foreach|] (var value in values)
                        {
                            count += value.Length;
                        }
                        return count;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GoTo01()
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
                public int GetSomething
                {
                    get
                    {
                        int x = 0;
                    someLabel:
                        x *= 2;
                        if (x < 100)
                        {
                            x++;
                            [|goto|] someLabel;
                        }
                        return x;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GoTo02()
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
                public int GetSomething
                {
                    get
                    {
                        int x = 0;
                        if (x < 100)
                        {
                            x++;
                            [|goto|] someLabel;
                        }
                    someLabel:
                        return x;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GoTo03()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Class(object state)
            {
                private readonly object _state = state;

                public int GetSomething
                {
                    get
                    {
                        switch (_state)
                        {
                            case int:
                            case long:
                            case double:
                                [|goto|] case_string;

                            case string:
                            case_string:
                                return (int)Type.GetTypeCode(_state.GetType());
                        }

                        return -1;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Loops01()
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
                public int GetSomething
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        var valuesCount = values.[|Count()|];
                        [|for|] (int i = 0; i < valuesCount; i++)
                        {
                            // Placeholder processing
                            var valueAt = values.[|ElementAt(i)|];
                            [|while|] (valueAt.Length > 0)
                            {
                                valueAt = valueAt.[|Substring(0)|];
                            }

                            [|do|]
                            {
                                var found = values.[|Where(static s => s.Substring(0).Length > 0)|];
                                values = found;
                            }
                            while (values.[|Count()|] > 0);
                        }

                        return valuesCount;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task WithYieldReturn01()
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
                public IEnumerable<int> GetSomething
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        int count = 0;
                        foreach (var value in values)
                        {
                            count += value.Length;
                        }
                        yield return count;

                        foreach (var value in values)
                        {
                            yield return value.Length;
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task WithYieldReturn02()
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
                public IEnumerable<int> GetSomething
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        var valuesCount = values.Count();
                        for (int i = 0; i < valuesCount; i++)
                        {
                            // Placeholder processing
                            var valueAt = values.ElementAt(i);
                            while (valueAt.Length > 0)
                            {
                                valueAt = valueAt.Substring(0);
                            }

                            do
                            {
                                var found = values.Where(static s => s.Substring(0).Length > 0);
                                values = found;
                            }
                            while (values.Count() > 0);

                            yield return values.Count();
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Indexer_Loops01()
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
                public int this[int index]
                {
                    get
                    {
                        IEnumerable<string> values = [];
                        var valuesCount = values.[|Count()|];
                        [|for|] (int i = 0; i < index; i++)
                        {
                            // Placeholder processing
                            var valueAt = values.[|ElementAt(i)|];
                            [|while|] (valueAt.Length > 0)
                            {
                                valueAt = valueAt.[|Substring(0)|];
                            }

                            [|do|]
                            {
                                var found = values.[|Where(static s => s.Substring(0).Length > 0)|];
                                values = found;
                            }
                            while (values.[|Count()|] > 0);
                        }

                        return valuesCount;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Event_Loops01()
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
                private event Action<int>? _underlying;

                public event Action<int> GotSomething
                {
                    add
                    {
                        IEnumerable<string> values = [];
                        var valuesCount = values.[|Count()|];
                        [|for|] (int i = 0; i < valuesCount; i++)
                        {
                            // Placeholder processing
                            var valueAt = values.[|ElementAt(i)|];
                            [|while|] (valueAt.Length > 0)
                            {
                                valueAt = valueAt.[|Substring(0)|];
                            }

                            [|do|]
                            {
                                var found = values.[|Where(static s => s.Substring(0).Length > 0)|];
                                values = found;
                            }
                            while (values.[|Count()|] > 0);
                        }
                        _underlying?.[|Invoke(0)|];
                        _underlying += value;
                    }
                    remove
                    {
                        IEnumerable<string> values = [];
                        var valuesCount = values.[|Count()|];
                        [|for|] (int i = 0; i < valuesCount; i++)
                        {
                            // Placeholder processing
                            var valueAt = values.[|ElementAt(i)|];
                            [|while|] (valueAt.Length > 0)
                            {
                                valueAt = valueAt.[|Substring(0)|];
                            }
            
                            [|do|]
                            {
                                var found = values.[|Where(static s => s.Substring(0).Length > 0)|];
                                values = found;
                            }
                            while (values.[|Count()|] > 0);
                        }
                        _underlying?.[|Invoke(0)|];
                        _underlying -= value;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task AutoProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Value => [|Compute()|];

                private int Compute() => 42;
            }
            """);
    }

    [Test]
    public async Task DynamicInvocation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Value
                {
                    get
                    {
                        dynamic target = this;
                        return target.[|GetValue()|];
                    }
                }

                private int GetValue() => 42;
            }
            """);
    }

    [Test]
    public async Task RefArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                private int _value;

                public int Value
                {
                    get
                    {
                        Fill(ref _value);
                        return _value;
                    }
                }

                private static void Fill(ref int value)
                {
                    value++;
                }
            }
            """);
    }

    [Test]
    public async Task ZeroArgumentInvocation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Value => [|GetHashCode()|];
            }
            """);
    }

    [Test]
    public async Task ScalarArgumentInvocation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private int _value;

                public int Value => Math.Abs(_value);
            }
            """);
    }

    [Test]
    public async Task MultipleInvocations_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Value
                {
                    get
                    {
                        [|Compute()|];
                        return [|Compute()|];
                    }
                }

                private int Compute() => 42;
            }
            """);
    }
}

