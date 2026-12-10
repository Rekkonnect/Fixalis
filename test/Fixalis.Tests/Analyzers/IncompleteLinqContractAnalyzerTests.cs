// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class IncompleteLinqContractAnalyzerTests
    : BaseDiagnosticTests<IncompleteLinqContractAnalyzer>
{
    [Test]
    public async Task ForeachPatternWithoutEnumerable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class [|Collection|]
            {
                public Enumerator GetEnumerator() => new();
            }

            public struct Enumerator
            {
                public bool MoveNext() => false;

                public int Current => 0;
            }
            """);
    }

    [Test]
    public async Task GenericEnumerable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections;
            using System.Collections.Generic;

            namespace Example;

            public class Collection : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => null!;

                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }
            """);
    }

    [Test]
    public async Task NonGenericEnumerable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections;

            namespace Example;

            public class Collection : IEnumerable
            {
                public IEnumerator GetEnumerator() => null!;
            }
            """);
    }

    [Test]
    public async Task IncompleteEnumerator_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Collection
            {
                public Enumerator GetEnumerator() => new();
            }

            public struct Enumerator
            {
                public bool MoveNext() => false;
            }
            """);
    }

    [Test]
    public async Task UnrelatedGetEnumerator_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Collection
            {
                public object GetEnumerator() => new();
            }
            """);
    }

    [Test]
    public async Task StructForeachPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public struct [|Collection|]
            {
                public Enumerator GetEnumerator() => new();
            }

            public struct Enumerator
            {
                public bool MoveNext() => false;

                public int Current => 0;
            }
            """);
    }

    [Test]
    public async Task NestedCollection_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Outer
            {
                public class [|Collection|]
                {
                    public Enumerator GetEnumerator() => new();
                }

                public struct Enumerator
                {
                    public bool MoveNext() => false;

                    public int Current => 0;
                }
            }
            """);
    }

    [Test]
    public async Task TwoCollections_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class [|FirstCollection|]
            {
                public Enumerator GetEnumerator() => new();
            }

            public class [|SecondCollection|]
            {
                public Enumerator GetEnumerator() => new();
            }

            public struct Enumerator
            {
                public bool MoveNext() => false;

                public int Current => 0;
            }
            """);
    }
}

