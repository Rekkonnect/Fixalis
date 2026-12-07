// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class GlobalUsingInFileWithOtherElementsAnalyzerTests
    : BaseDiagnosticTests<GlobalUsingInFileWithOtherElementsAnalyzer>
{
    [Test]
    public async Task GlobalUsingWithOtherElements_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            [|global|] using System;

            namespace Example;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task GlobalUsingOnlyFile_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            global using System;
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
    public async Task NoUsing_NoDiagnostics()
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
    public async Task GlobalUsingWithTypeDeclaration_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            [|global|] using System;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task GlobalUsingWithRegularUsing_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            [|global|] using System;
            using System.Text;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task GlobalUsingWithNamespaceOnly_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            [|global|] using System;

            namespace Example;
            """);
    }

    [Test]
    public async Task MultipleGlobalUsings_ReportsSingleDiagnostic()
    {
        await TestCodeAsync(
            """
            global using System;
            [|global|] using System.Text;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task MultipleGlobalUsingsOnly_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            global using System;
            global using System.Text;
            """);
    }
}

