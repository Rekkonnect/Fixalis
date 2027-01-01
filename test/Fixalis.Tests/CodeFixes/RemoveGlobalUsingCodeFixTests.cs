// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class RemoveGlobalUsingCodeFixTests
    : BaseCodeFixTests<GlobalUsingInFileWithOtherElementsAnalyzer, RemoveGlobalUsingCodeFix>
{
    [Test]
    public async Task SingleGlobalUsing_RemovesUsing()
    {
        Test.CodeActionEquivalenceKey = RemoveGlobalUsingCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            [|global|] using System;

            public class Program
            {
            }
            """,
            """

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task MultipleGlobalUsings_RemoveEachIndependently()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = RemoveGlobalUsingCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            [|global|] using System;
            [|global|] using System.Text;

            public class Program
            {
            }
            """,
            """

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task NoDiagnostic_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System;

            public class Program
            {
            }
            """);
    }
}

