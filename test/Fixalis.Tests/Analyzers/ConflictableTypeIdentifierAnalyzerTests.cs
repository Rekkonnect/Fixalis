// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ConflictableTypeIdentifierAnalyzerTests
    : BaseDiagnosticTests<ConflictableTypeIdentifierAnalyzer>
{
    [Test]
    public async Task GlobalType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            public class [|Program|] { }
            """);
    }

    [Test]
    public async Task NamespacedType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task GlobalTypeWithNamespace_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace System;

            public class Object { }
            """);
    }

    [Test]
    public async Task NestedType_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            public class [|Outer|]
            {
                public class [|Inner|]
                {
                }
            }
            """);
    }

    [Test]
    public async Task GenericType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            public class [|Box|]<T>
            {
            }
            """);
    }

    [Test]
    public async Task StructType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            public struct [|Point|]
            {
                public int X;
            }
            """);
    }

    [Test]
    public async Task GlobalAnonymousType_ReportsOnlyContainer()
    {
        await TestCodeAsync(
            """
            public class [|Container|]
            {
                public object Value = new { Answer = 42 };
            }
            """);
    }

    [Test]
    public async Task NestedTypeInNamespacedType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example
            {
                public class Outer
                {
                    public class Inner
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleGlobalTypes_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            public class [|First|]
            {
            }

            public class [|Second|]
            {
            }
            """);
    }
}

