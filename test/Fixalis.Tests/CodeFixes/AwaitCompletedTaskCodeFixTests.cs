// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class AwaitCompletedTaskCodeFixTests
    : BaseCodeFixTests<AwaitCompletedTaskAnalyzer, AwaitCompletedTaskCodeFix>
{
    public AwaitCompletedTaskCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = AwaitCompletedTaskCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task RemovesCompletedTaskStatement()
    {
        await TestCodeFixAsync(
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    Console.WriteLine("before");
                    await [|Task.CompletedTask|];
                    Console.WriteLine("after");
                }
            }
            """,
            """
            using System;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    Console.WriteLine("before");
                    Console.WriteLine("after");
                }
            }
            """);
    }

    [Test]
    public async Task ReplacesFromResultWithValue()
    {
        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> ComputeAsync()
                {
                    var value = await [|Task.FromResult(Compute())|];
                    return value;
                }

                private static int Compute() => 42;
            }
            """,
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> ComputeAsync()
                {
                    var value = Compute();
                    return value;
                }

                private static int Compute() => 42;
            }
            """);
    }

    [Test]
    public async Task ConfigureAwaitChain_RemovesStatement()
    {
        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await [|Task.CompletedTask|].ConfigureAwait(false);
                }
            }
            """,
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                }
            }
            """);
    }

    [Test]
    public async Task EmbeddedInIf_ReplacesWithEmptyBlock()
    {
        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(bool flag)
                {
                    if (flag)
                        await [|Task.CompletedTask|];
                }
            }
            """,
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync(bool flag)
                {
                    if (flag)
                        { }
                }
            }
            """);
    }

    [Test]
    public async Task FromResultInBinaryExpression_Parenthesizes()
    {
        await TestCodeFixAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> TotalAsync(int a, int b)
                {
                    return 2 * await [|Task.FromResult(a + b)|];
                }
            }
            """,
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task<int> TotalAsync(int a, int b)
                {
                    return 2 * (a + b);
                }
            }
            """);
    }

    [Test]
    public async Task BatchRemovesInTwoDocuments()
    {
        var sources = new TestSourceFile[]
        {
            new("First.cs",
                """
                using System.Threading.Tasks;

                namespace Example;

                public class First
                {
                    public async Task RunAsync()
                    {
                        await [|Task.CompletedTask|];
                    }
                }
                """),
            new("Second.cs",
                """
                using System.Threading.Tasks;

                namespace Example;

                public class Second
                {
                    public async Task RunAsync()
                    {
                        await [|Task.CompletedTask|];
                    }
                }
                """),
        };

        var fixedSources = new TestSourceFile[]
        {
            new("First.cs",
                """
                using System.Threading.Tasks;

                namespace Example;

                public class First
                {
                    public async Task RunAsync()
                    {
                    }
                }
                """),
            new("Second.cs",
                """
                using System.Threading.Tasks;

                namespace Example;

                public class Second
                {
                    public async Task RunAsync()
                    {
                    }
                }
                """),
        };

        await TestCodeFixAsync(sources, fixedSources);
    }

    [Test]
    public async Task RealAwait_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async Task RunAsync()
                {
                    await Task.Delay(1);
                }
            }
            """);
    }
}

