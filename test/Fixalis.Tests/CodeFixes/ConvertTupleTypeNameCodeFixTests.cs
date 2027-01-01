// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class ConvertTupleTypeNameCodeFixTests
    : BaseCodeFixTests<AvoidTupleTypeNameAnalyzer, ConvertTupleTypeNameCodeFix>
{
    [Test]
    public async Task ValueTuple_ConvertsToTupleSyntax()
    {
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.ValueTupleEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public [|ValueTuple|]<int, string> Process()
                {
                    return (1, "");
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int, string) Process()
                {
                    return (1, "");
                }
            }
            """);
    }

    [Test]
    public async Task QualifiedValueTuple_ConvertsToTupleSyntax()
    {
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.ValueTupleEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public System.[|ValueTuple|]<int, string> Process()
                {
                    return (1, "");
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int, string) Process()
                {
                    return (1, "");
                }
            }
            """);
    }

    [Test]
    public async Task Tuple_ConvertsToValueTupleSyntax()
    {
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.TupleEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process([|Tuple|]<int, string> value)
                {
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process((int, string) value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task EightArityValueTuple_FlattensRest()
    {
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.ValueTupleEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public [|ValueTuple|]<int, int, int, int, int, int, int, [|ValueTuple|]<int, int>> Process()
                {
                    return (1, 2, 3, 4, 5, 6, 7, 8, 9);
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int, int, int, int, int, int, int, int, int) Process()
                {
                    return (1, 2, 3, 4, 5, 6, 7, 8, 9);
                }
            }
            """);
    }

    [Test]
    public async Task BatchValueTuples_ConvertsBoth()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.ValueTupleEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public [|ValueTuple|]<int, string> First { get; set; }

                public [|ValueTuple|]<bool, long> Second { get; set; }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int, string) First { get; set; }

                public (bool, long) Second { get; set; }
            }
            """);
    }

    [Test]
    public async Task BatchNestedValueTuple_ConvertsBoth()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.ValueTupleEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public [|ValueTuple|]<[|ValueTuple|]<int, int>, string> Process()
                {
                    return ((1, 2), "");
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public ((int, int), string) Process()
                {
                    return ((1, 2), "");
                }
            }
            """);
    }

    [Test]
    public async Task TupleSyntax_NoCodeFix()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public (int, string) Process()
                {
                    return (1, "");
                }
            }
            """);
    }

    [Test]
    public async Task ValueTuple_ExtractsNamedRecordStruct()
    {
        // The extraction adds a document, so the classic batch fixer cannot
        // merge two of its actions; the harness fix-all check is skipped.
        Test.CodeFixTestBehaviors = CodeFixTestBehaviors.SkipFixAllCheck;
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.ExtractionEquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    using System;

                    namespace Example;

                    public class Program
                    {
                        public [|ValueTuple|]<int, string> Values()
                        {
                            return (1, "a");
                        }
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    using System;

                    namespace Example;

                    public class Program
                    {
                        public Values Values()
                        {
                            return new Values(1, "a");
                        }
                    }
                    """),
                new("Example/Values.cs",
                    """
                    namespace Example;

                    public record struct Values(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task Tuple_ExtractsNamedRecordClass()
    {
        // The extraction adds a document, so the classic batch fixer cannot
        // merge two of its actions; the harness fix-all check is skipped.
        Test.CodeFixTestBehaviors = CodeFixTestBehaviors.SkipFixAllCheck;
        Test.CodeActionEquivalenceKey = ConvertTupleTypeNameCodeFix.ExtractionEquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    using System;

                    namespace Example;

                    public class Program
                    {
                        public [|Tuple|]<int, string> Snapshot { get; set; } = new [|Tuple|]<int, string>(1, "a");
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    using System;

                    namespace Example;

                    public class Program
                    {
                        public Snapshot Snapshot { get; set; } = new Snapshot(1, "a");
                    }
                    """),
                new("Example/Snapshot.cs",
                    """
                    namespace Example;

                    public record class Snapshot(int Id, string Text);

                    """),
            ]);
    }
}

