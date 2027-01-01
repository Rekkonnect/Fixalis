// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class LocalFunctionTailAnalyzerTests
    : BaseDiagnosticTests<LocalFunctionTailAnalyzer>
{
    [Test]
    public async Task StatementBeforeLocalFunction_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Local();
                    System.Console.WriteLine("done");

                    void {|FXL0102:Local|}()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task FirstStatementIsLocalFunction_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void {|FXL0102:Local|}()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ReturnBeforeLocalFunctions_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Local();
                    return;

                    void Local()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ThrowBeforeLocalFunctions_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    throw new System.InvalidOperationException();

                    void Local()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NoLocalFunctions_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    System.Console.WriteLine("done");
                }
            }
            """);
    }

    [Test]
    public async Task TwoMethods_ReportOnceEach()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void First()
                {
                    void {|FXL0102:One|}()
                    {
                    }
                }

                public void Second()
                {
                    void {|FXL0102:Two|}()
                    {
                    }
                }
            }
            """);
    }
}

