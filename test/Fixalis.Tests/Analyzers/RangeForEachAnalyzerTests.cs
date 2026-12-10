// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RangeForEachAnalyzerTests
    : BaseDiagnosticTests<RangeForEachAnalyzer>
{
    // The canonical range enumerator extension. It is source-defined so the
    // analyzer can find it through the compilation, and its shape is the one a
    // `foreach (var i in start..end)` expansion would consume.
    private const string RangeEnumeratorSource = """
        using System;
        using System.Collections;
        using System.Collections.Generic;

        namespace Example
        {
            public static class RangeExtensions
            {
                public static RangeEnumerator GetEnumerator(this Range range)
                    => new RangeEnumerator(range);
            }

            public struct RangeEnumerator : IEnumerator<int>
            {
                private readonly int _start;
                private readonly int _end;
                private int _current;

                public RangeEnumerator(Range range)
                {
                    _start = range.Start.Value;
                    _end = range.End.Value;
                    _current = _start - 1;
                }

                public int Current => _current;

                object IEnumerator.Current => Current;

                public bool MoveNext()
                {
                    _current++;
                    return _current < _end;
                }

                public void Reset() => _current = _start - 1;

                public void Dispose()
                {
                }
            }
        }
        """;

    // A non-range extension: the receiver type is not System.Range, so the
    // analyzer must not treat it as a range enumerator.
    private const string SpanEnumeratorSource = """
        using System;
        using System.Collections;
        using System.Collections.Generic;

        namespace Example
        {
            public static class SpanExtensions
            {
                public static SpanEnumerator GetEnumerator(this Memory<int> memory)
                    => new SpanEnumerator();
            }

            public struct SpanEnumerator : IEnumerator<int>
            {
                public int Current => 0;
                object IEnumerator.Current => Current;
                public bool MoveNext() => false;
                public void Reset()
                {
                }
                public void Dispose()
                {
                }
            }
        }
        """;

    // A static (non-extension) GetEnumerator for System.Range. It cannot be
    // used by `foreach`, so it must not enable the rule.
    private const string StaticRangeEnumeratorSource = """
        using System;
        using System.Collections;
        using System.Collections.Generic;

        namespace Example
        {
            public static class RangeHelpers
            {
                public static RangeEnumerator GetEnumerator(Range range)
                    => new RangeEnumerator();
            }

            public struct RangeEnumerator : IEnumerator<int>
            {
                public int Current => 0;
                object IEnumerator.Current => Current;
                public bool MoveNext() => false;
                public void Reset()
                {
                }
                public void Dispose()
                {
                }
            }
        }
        """;

    // A range enumerator whose return type exposes a parameterless instance
    // GetEnumerator returning a foreach-consumable type. The analyzer must
    // follow that chain rather than only checking IEnumerable/IEnumerator.
    private const string ChainedRangeEnumeratorSource = """
        using System;
        using System.Collections.Generic;

        namespace Example
        {
            public static class RangeExtensions
            {
                public static Wrapper GetEnumerator(this Range range)
                    => new Wrapper();
            }

            public sealed class Wrapper
            {
                public IEnumerable<int> GetEnumerator() => [];
            }
        }
        """;

    // A range enumerator that returns a non-generic IEnumerable, which foreach
    // can still consume (the element type is object).
    private const string NonGenericRangeEnumeratorSource = """
        using System;
        using System.Collections;

        namespace Example
        {
            public static class RangeExtensions
            {
                public static RangeEnumerator GetEnumerator(this Range range)
                    => new RangeEnumerator();
            }

            public struct RangeEnumerator : IEnumerable
            {
                public IEnumerator GetEnumerator() => new Enumerator();

                private struct Enumerator : IEnumerator
                {
                    public object Current => 0;

                    public bool MoveNext() => false;

                    public void Reset()
                    {
                    }
                }
            }
        }
        """;

    // A range enumerator that yields a sequence of nested wrapper types, so the
    // analyzer must follow the GetEnumerator chain to decide enumerability.
    private const string NestedRangeEnumeratorSource = """
        using System;
        using System.Collections;
        using System.Collections.Generic;

        namespace Example
        {
            public static class RangeExtensions
            {
                public static OuterRangeEnumerator GetEnumerator(this Range range)
                    => new OuterRangeEnumerator();
            }

            public struct OuterRangeEnumerator
            {
                public InnerRangeEnumerator GetEnumerator() => new InnerRangeEnumerator();

                public bool MoveNext() => false;

                public int Current => 0;
            }

            public struct InnerRangeEnumerator
            {
                public int Current => 0;

                public bool MoveNext() => false;

                public void Reset()
                {
                }

                public void Dispose()
                {
                }
            }
        }
        """;

    // A range enumerator whose shape is invalid: Current and MoveNext exist but
    // are not public, so foreach cannot consume the return type.
    private const string NonPublicRangeEnumeratorSource = """
        using System;
        using System.Collections;
        using System.Collections.Generic;

        namespace Example
        {
            public static class RangeExtensions
            {
                public static RangeEnumerator GetEnumerator(this Range range)
                    => new RangeEnumerator();
            }

            public sealed class RangeEnumerator
            {
                int Current => 0;

                bool MoveNext() => false;

                void Reset()
                {
                }
            }
        }
        """;

    // A second, unrelated range enumerator. Two candidates make the expansion
    // ambiguous, so the rule must stay quiet.
    private const string AmbiguousRangeEnumeratorSource = """
        using System;
        using System.Collections;
        using System.Collections.Generic;

        namespace Example
        {
            public static class OtherRangeExtensions
            {
                public static OtherRangeEnumerator GetEnumerator(this Range range)
                    => new OtherRangeEnumerator();
            }

            public struct OtherRangeEnumerator : IEnumerator<int>
            {
                public int Current => 0;
                object IEnumerator.Current => Current;
                public bool MoveNext() => false;
                public void Reset()
                {
                }
                public void Dispose()
                {
                }
            }
        }
        """;

    private async Task TestCodeWithSourceAsync(
        string enumeratorSource,
        string source)
    {
        await TestCodeAsync(
        [
            new TestSourceFile("RangeEnumerator.cs", enumeratorSource),
            new TestSourceFile("TestSource.cs", source),
        ]);
    }

    private Task TestCodeWithEnumeratorAsync(string source)
        => TestCodeWithSourceAsync(RangeEnumeratorSource, source);

    [Test]
    public async Task ForLoopWithRangeEnumerator_ReportsDiagnostic()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    [|for|] (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ForLoopWithConstantBounds_ReportsDiagnostic()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    [|for|] (int i = 0; i < 10; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ForLoopUsingVariableInBody_ReportsDiagnostic()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Sum(int start, int end)
                {
                    var total = 0;
                    [|for|] (int i = start; i < end; i++)
                    {
                        total += i;
                    }

                    return total;
                }
            }
            """);
    }

    [Test]
    public async Task NoRangeEnumerator_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    for (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LessThanOrEqual_NoDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    for (int i = start; i <= end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task DecrementingLoop_NoDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    for (int i = end - 1; i >= start; i--)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonIntVariable_NoDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(long start, long end)
                {
                    for (long i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDeclarations_NoDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    for (int i = start, j = 0; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ExtraInitializer_NoDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    int other = 0;
                    for (int i = start; i < end; other = i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonRangeEnumeratorExtension_NoDiagnostics()
    {
        await TestCodeWithSourceAsync(
            SpanEnumeratorSource,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    for (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonExtensionGetEnumerator_NoDiagnostics()
    {
        await TestCodeWithSourceAsync(
            StaticRangeEnumeratorSource,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    for (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ChainedRangeEnumerator_ReportsDiagnostic()
    {
        await TestCodeWithSourceAsync(
            ChainedRangeEnumeratorSource,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    [|for|] (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonGenericRangeEnumerator_ReportsDiagnostic()
    {
        await TestCodeWithSourceAsync(
            NonGenericRangeEnumeratorSource,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    [|for|] (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NestedRangeEnumerator_ReportsDiagnostic()
    {
        await TestCodeWithSourceAsync(
            NestedRangeEnumeratorSource,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    [|for|] (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonPublicEnumeratorPattern_NoDiagnostics()
    {
        await TestCodeWithSourceAsync(
            NonPublicRangeEnumeratorSource,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    for (int i = start; i < end; i++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task AmbiguousRangeEnumerators_NoDiagnostics()
    {
        await TestCodeAsync(
        [
            new TestSourceFile("RangeEnumerator.cs", RangeEnumeratorSource),
            new TestSourceFile("OtherRangeEnumerator.cs", AmbiguousRangeEnumeratorSource),
            new TestSourceFile("TestSource.cs", """
                using System;

                namespace Example;

                public class Program
                {
                    public void Run(int start, int end)
                    {
                        for (int i = start; i < end; i++)
                        {
                        }
                    }
                }
                """),
        ]);
    }

    [Test]
    public async Task WhileLoop_NoDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    while (start < end)
                    {
                        start++;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ForeachLoop_NoDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(Range range)
                {
                    foreach (var i in range)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ForLoopInLocalFunction_ReportsDiagnostic()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    void Local(int first, int last)
                    {
                        [|for|] (int i = first; i < last; i++)
                        {
                        }
                    }

                    Local(start, end);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleForLoops_ReportsDiagnostics()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    [|for|] (int i = start; i < end; i++)
                    {
                    }

                    [|for|] (int j = start; j < end; j++)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MixedLoops_ReportsSingleDiagnostic()
    {
        await TestCodeWithEnumeratorAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int start, int end)
                {
                    [|for|] (int i = start; i < end; i++)
                    {
                    }

                    for (int j = end - 1; j >= start; j--)
                    {
                    }

                    for (long k = start; k < end; k++)
                    {
                    }
                }
            }
            """);
    }
}

