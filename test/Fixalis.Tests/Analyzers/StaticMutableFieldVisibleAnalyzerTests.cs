// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class StaticMutableFieldVisibleAnalyzerTests
    : BaseDiagnosticTests<StaticMutableFieldVisibleAnalyzer>
{
    [Test]
    public async Task PublicStaticField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public static object [|Value|] = new();
            }
            """);
    }

    [Test]
    public async Task ProtectedStaticField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                protected static object [|Value|] = new();
            }
            """);
    }

    [Test]
    public async Task ProtectedInternalStaticField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                protected internal static object [|Value|] = new();
            }
            """);
    }

    [Test]
    public async Task PrivateStaticField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                private static object Value = new();
            }
            """);
    }

    [Test]
    public async Task ReadOnlyStaticField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public static readonly object Value = new();
            }
            """);
    }

    [Test]
    public async Task ConstField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public const int Value = 1;
            }
            """);
    }

    [Test]
    public async Task InstanceField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public object Value = new();
            }
            """);
    }

    [Test]
    public async Task InternalStaticField_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                internal static object Value = new();
            }
            """);
    }

    [Test]
    public async Task StaticFieldInNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Container
            {
                public class Nested
                {
                    public static int [|Counter|];
                }
            }
            """);
    }

    [Test]
    public async Task MultipleVisibleStaticFields_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public static int [|First|];

                public static string [|Second|] = string.Empty;
            }
            """);
    }
}

