// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class ConstantOnLhsCodeFixTests
    : BaseCodeFixTests<ConstantOnLhsAnalyzer, ConstantOnLhsCodeFix>
{
    [Test]
    public async Task Equals_SwapsOperands()
    {
        Test.CodeActionEquivalenceKey = ConstantOnLhsCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return [|5|] == value;
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value == 5;
                }
            }
            """);
    }

    [Test]
    public async Task LessThan_FlipsOperator()
    {
        Test.CodeActionEquivalenceKey = ConstantOnLhsCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return [|5|] < value;
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value > 5;
                }
            }
            """);
    }

    [Test]
    public async Task LessThanOrEqual_FlipsOperator()
    {
        Test.CodeActionEquivalenceKey = ConstantOnLhsCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return [|5|] <= value;
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value >= 5;
                }
            }
            """);
    }

    [Test]
    public async Task GreaterThan_FlipsOperator()
    {
        Test.CodeActionEquivalenceKey = ConstantOnLhsCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return [|5|] > value;
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value < 5;
                }
            }
            """);
    }

    [Test]
    public async Task GreaterThanOrEqual_FlipsOperator()
    {
        Test.CodeActionEquivalenceKey = ConstantOnLhsCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return [|5|] >= value;
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value <= 5;
                }
            }
            """);
    }

    [Test]
    public async Task BatchComparisons_SwapsAll()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = ConstantOnLhsCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool First(int value) => [|5|] == value;

                public bool Second(int value) => [|5|] < value;
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool First(int value) => value == 5;

                public bool Second(int value) => value > 5;
            }
            """);
    }

    [Test]
    public async Task ConstantOnRight_NoCodeFix()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value == 5;
                }
            }
            """);
    }

    [Test]
    public async Task NotEquals_SwapsOperands()
    {
        Test.CodeActionEquivalenceKey = ConstantOnLhsCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return [|5|] != value;
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(int value)
                {
                    return value != 5;
                }
            }
            """);
    }
}

