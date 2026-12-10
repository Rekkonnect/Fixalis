// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class MemberNotNullAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<MemberNotNullAttributeMisuseAnalyzer>
{
    [Test]
    public async Task InvalidMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [[|MemberNotNull("_nonexistent")|]]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task ValidMember_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNull(nameof(_key))]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenOnNonBooleanMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [[|MemberNotNullWhen(true, nameof(_key))|]]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenOnBooleanMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNullWhen(true, nameof(_key))]
                public bool TryInitialize()
                {
                    _key = "value";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task EmptyMemberList_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _value;

                [[|MemberNotNull()|]]
                public void Initialize()
                {
                    _value = "value";
                }
            }
            """);
    }

    [Test]
    public async Task EmptyMemberNotNullWhenList_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _value;

                [[|MemberNotNullWhen(true)|]]
                public bool TryInitialize()
                {
                    _value = "value";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task StaticMemberMatches_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private static string? _key;

                [MemberNotNull(nameof(_key))]
                public static void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task NestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    private string? _key;

                    [[|MemberNotNull("_missing")|]]
                    public void Initialize()
                    {
                        _key = "value";
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoMethods_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [[|MemberNotNull("_first")|]]
                public void InitializeFirst()
                {
                }

                [[|MemberNotNull("_second")|]]
                public void InitializeSecond()
                {
                }
            }
            """);
    }
    [Test]
    public async Task OtherCodeAnalysisAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [return: MaybeNull]
                public string? GetValue()
                {
                    return null;
                }
            }
            """);
    }
}

