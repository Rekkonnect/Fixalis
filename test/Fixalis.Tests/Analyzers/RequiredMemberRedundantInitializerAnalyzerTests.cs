// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RequiredMemberRedundantInitializerAnalyzerTests
    : BaseDiagnosticTests<RequiredMemberRedundantInitializerAnalyzer>
{
    [Test]
    public async Task RequiredPropertyCollectionExpression_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] CountriesOfResidence { get; set; } = [|[]|];
            }
            """);
    }

    [Test]
    public async Task RequiredFieldArrayCreation_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] Countries = [|new string[2]|];
            }
            """);
    }

    [Test]
    public async Task RequiredPropertyNewList_Reports()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public sealed class Settings
            {
                public required List<string> Countries { get; set; } = [|new List<string>()|];
            }
            """);
    }

    [Test]
    public async Task ScalarInitializer_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required int RetryCount { get; set; } = [|3|];
            }
            """);
    }

    [Test]
    public async Task NullInitializer_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string? Name { get; set; } = [|null|];
            }
            """);
    }

    [Test]
    public async Task DefaultInitializer_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required int RetryCount { get; set; } = [|default|];
            }
            """);
    }

    [Test]
    public async Task SetsRequiredMembersConstructor_Reports()
    {
        await TestCodeAsync(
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

    [Test]
    public async Task NonRequiredField_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public string[] Countries = [];
            }
            """);
    }

    [Test]
    public async Task RequiredPropertyWithoutInitializer_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] Countries { get; set; }
            }
            """);
    }

    [Test]
    public async Task RequiredFieldWithoutInitializer_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class Settings
            {
                public required string[] Countries;
            }
            """);
    }

    [Test]
    public async Task RequiredMembersInTwoTypes_ReportEach()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public sealed class First
            {
                public required string[] Countries { get; set; } = [|[]|];
            }

            public sealed class Second
            {
                public required string[] Countries { get; set; } = [|[]|];
            }
            """);
    }
}

