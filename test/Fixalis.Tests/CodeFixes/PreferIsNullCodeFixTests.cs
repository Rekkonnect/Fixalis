// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class PreferIsNullCodeFixTests
    : BaseCodeFixTests<PreferIsNullAnalyzer, PreferIsNullCodeFix>
{
    [Test]
    public async Task EqualsNull_ConvertsToIsNull()
    {
        Test.CodeActionEquivalenceKey = PreferIsNullCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|value == null|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return value is null;
                }
            }
            """);
    }

    [Test]
    public async Task NotEqualsNull_ConvertsToIsNotNull()
    {
        Test.CodeActionEquivalenceKey = PreferIsNullCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|value != null|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return value is not null;
                }
            }
            """);
    }

    [Test]
    public async Task NullOnLeft_ConvertsToIsNull()
    {
        Test.CodeActionEquivalenceKey = PreferIsNullCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|null == value|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return value is null;
                }
            }
            """);
    }

    [Test]
    public async Task ComplexOperand_AddsParentheses()
    {
        Test.CodeActionEquivalenceKey = PreferIsNullCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(bool condition, string first, string second)
                {
                    return [|(condition ? first : second) == null|];
                }
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool Process(bool condition, string first, string second)
                {
                    return (condition ? first : second) is null;
                }
            }
            """);
    }

    [Test]
    public async Task BatchEqualsAndNotEquals_ConvertsBoth()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = PreferIsNullCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public bool First(string value) => [|value == null|];

                public bool Second(string value) => [|value != null|];
            }
            """,
            """
            namespace Example;

            public class Program
            {
                public bool First(string value) => value is null;

                public bool Second(string value) => value is not null;
            }
            """);
    }

    [Test]
    public async Task OverloadedEquals_ConvertsToIsNull()
    {
        Test.CodeActionEquivalenceKey = PreferIsNullCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            #nullable enable

            namespace Example;

            public class Marker
            {
                public static bool operator ==(Marker? left, Marker? right)
                {
                    return ReferenceEquals(left, right);
                }

                public static bool operator !=(Marker? left, Marker? right)
                {
                    return !(left == right);
                }

                public override bool Equals(object? obj)
                {
                    return ReferenceEquals(this, obj);
                }

                public override int GetHashCode()
                {
                    return 0;
                }
            }

            public class Program
            {
                public bool Process(Marker? value)
                {
                    return [|value == null|];
                }
            }
            """,
            """
            #nullable enable

            namespace Example;

            public class Marker
            {
                public static bool operator ==(Marker? left, Marker? right)
                {
                    return ReferenceEquals(left, right);
                }

                public static bool operator !=(Marker? left, Marker? right)
                {
                    return !(left == right);
                }

                public override bool Equals(object? obj)
                {
                    return ReferenceEquals(this, obj);
                }

                public override int GetHashCode()
                {
                    return 0;
                }
            }

            public class Program
            {
                public bool Process(Marker? value)
                {
                    return value is null;
                }
            }
            """);
    }

    [Test]
    public async Task IsPattern_NoCodeFix()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return value is null;
                }
            }
            """);
    }
}

