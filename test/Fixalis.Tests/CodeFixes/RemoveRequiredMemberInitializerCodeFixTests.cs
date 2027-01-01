// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class RemoveRequiredMemberInitializerCodeFixTests
    : BaseCodeFixTests<RequiredMemberRedundantInitializerAnalyzer, RemoveRequiredMemberInitializerCodeFix>
{
    public RemoveRequiredMemberInitializerCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = RemoveRequiredMemberInitializerCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task RemovesPropertyCollectionExpression()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] CountriesOfResidence { get; set; } = [|[]|];
            }
            """,
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] CountriesOfResidence { get; set; }
            }
            """);
    }

    [Test]
    public async Task RemovesFieldArrayCreation()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] Countries = [|new string[2]|];
            }
            """,
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] Countries;
            }
            """);
    }

    [Test]
    public async Task RemovesPropertyNewList()
    {
        await TestCodeFixAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public sealed class Settings
            {
                public required List<string> Countries { get; set; } = [|new List<string>()|];
            }
            """,
            """
            using System.Collections.Generic;

            namespace Example;

            public sealed class Settings
            {
                public required List<string> Countries { get; set; }
            }
            """);
    }

    [Test]
    public async Task RemovesScalarInitializer()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required int RetryCount { get; set; } = [|3|];
            }
            """,
            """
            namespace Example;

            public sealed class Settings
            {
                public required int RetryCount { get; set; }
            }
            """);
    }

    [Test]
    public async Task RemovesNullInitializer()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string? Name { get; set; } = [|null|];
            }
            """,
            """
            namespace Example;

            public sealed class Settings
            {
                public required string? Name { get; set; }
            }
            """);
    }

    [Test]
    public async Task RemovesSetsRequiredMembersInitializer()
    {
        await TestCodeFixAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public sealed class Settings
            {
                [SetsRequiredMembers]
                public Settings()
                {
                }

                public required string[] CountriesOfResidence { get; set; } = [|[]|];
            }
            """,
            """
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public sealed class Settings
            {
                [SetsRequiredMembers]
                public Settings()
                {
                }

                public required string[] CountriesOfResidence { get; set; }
            }
            """);
    }

    [Test]
    public async Task BatchRemovesBothMembers()
    {
        await TestBatchCodeFixAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] Countries { get; set; } = [|[]|];
                public required string[] Cities { get; set; } = [|new string[1]|];
            }
            """,
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] Countries { get; set; }
                public required string[] Cities { get; set; }
            }
            """);
    }

    [Test]
    public async Task NoRequiredModifier_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public string[] Countries { get; set; } = [];
            }
            """);
    }
}

