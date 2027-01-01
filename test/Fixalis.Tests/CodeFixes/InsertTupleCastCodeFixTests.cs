// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class InsertTupleCastCodeFixTests
    : BaseCodeFixTests<UnmatchedTupleFieldNamesAnalyzer, InsertTupleCastCodeFix>
{
    [Test]
    public async Task Assignment_InsertsCast()
    {
        Test.CodeActionEquivalenceKey = InsertTupleCastCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) source = (1, 2);
                    (int c, int d) target = [|source|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) source = (1, 2);
                    (int c, int d) target = ((int c, int d))source;
                }
            }
            """);
    }

    [Test]
    public async Task Argument_InsertsCast()
    {
        Test.CodeActionEquivalenceKey = InsertTupleCastCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process((int a, int b) value)
                {
                    Consume([|value|]);
                }

                private void Consume((int c, int d) value)
                {
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process((int a, int b) value)
                {
                    Consume(((int c, int d))value);
                }

                private void Consume((int c, int d) value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task Return_InsertsCast()
    {
        Test.CodeActionEquivalenceKey = InsertTupleCastCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public (int c, int d) Process((int a, int b) value)
                {
                    return [|value|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public (int c, int d) Process((int a, int b) value)
                {
                    return ((int c, int d))value;
                }
            }
            """);
    }

    [Test]
    public async Task BatchAssignments_InsertBothCasts()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = InsertTupleCastCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) first = (1, 2);
                    (int c, int d) second = (3, 4);
                    (int e, int f) firstTarget = [|first|];
                    (int g, int h) secondTarget = [|second|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) first = (1, 2);
                    (int c, int d) second = (3, 4);
                    (int e, int f) firstTarget = ((int e, int f))first;
                    (int g, int h) secondTarget = ((int g, int h))second;
                }
            }
            """);
    }

    [Test]
    public async Task ConditionalOperand_AddsParentheses()
    {
        Test.CodeActionEquivalenceKey = InsertTupleCastCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(bool condition, (int a, int b) first, (int a, int b) second)
                {
                    (int c, int d) target = [|condition ? first : second|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public void Process(bool condition, (int a, int b) first, (int a, int b) second)
                {
                    (int c, int d) target = ((int c, int d))(condition ? first : second);
                }
            }
            """);
    }

    [Test]
    public async Task MatchingNames_NoCodeFix()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) source = (1, 2);
                    (int a, int b) target = source;
                }
            }
            """);
    }
}

