// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RedundantNamespaceAliasAnalyzerTests
    : BaseDiagnosticTests<RedundantNamespaceAliasAnalyzer>
{
    [Test]
    public async Task RedundantAlias_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using [|KeyNotFoundException|] = System.Collections.Generic.KeyNotFoundException;

            namespace Example;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task NonRedundantAlias_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using Short = VeryNamespace.Deep.Nested.LongTypeName;

            namespace VeryNamespace.Deep.Nested
            {
                public class LongTypeName { }
            }

            namespace Example
            {
                public class Program { }
            }
            """);
    }

    [Test]
    public async Task RegularUsing_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task NestedClassAlias_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using X = Outer.Inner;

            public class Outer
            {
                public class Inner { }
            }

            namespace Example
            {
                public class Program { }
            }
            """);
    }

    [Test]
    public async Task AliasInsideNamespace_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example
            {
                using [|Exception|] = System.Exception;

                public class Program
                {
                }
            }
            """);
    }

    [Test]
    public async Task AliasUsedInGeneric_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using [|KeyNotFoundException|] = System.Collections.Generic.KeyNotFoundException;

            namespace Example;

            public class Program
            {
                public System.Collections.Generic.List<KeyNotFoundException> Values { get; } = [];
            }
            """);
    }

    [Test]
    public async Task MultipleRedundantAliases_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using [|String|] = System.String;
            using [|Exception|] = System.Exception;

            namespace Example;

            public class Program
            {
            }
            """);
    }
}

