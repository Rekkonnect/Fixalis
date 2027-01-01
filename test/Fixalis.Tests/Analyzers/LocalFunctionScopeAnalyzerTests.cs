// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class LocalFunctionScopeAnalyzerTests
    : BaseDiagnosticTests<LocalFunctionScopeAnalyzer>
{
    [Test]
    public async Task SingleIfBlock_Reports()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    int value = 42;

                    void {|FXL0103:Local|}()
                    {
                        Console.WriteLine(condition);
                        Console.WriteLine(value);
                    }

                    if (condition)
                    {
                        Local();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task OwnLocalDeclaredAfterTargetBlock_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    if (condition)
                    {
                        Local();
                    }

                    void Local()
                    {
                        int x = 1;
                        Console.WriteLine(x);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task SiblingBlocksInLoop_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void {|FXL0103:Local|}()
                    {
                    }

                    for (int i = 0; i < 1; i++)
                    {
                        Local();

                        if (condition)
                        {
                            Local();
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoSeparateBlocks_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool first, bool second)
                {
                    void Local()
                    {
                    }

                    if (first)
                    {
                        Local();
                    }

                    if (second)
                    {
                        Local();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Recursive_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void Local()
                    {
                        Local();
                    }

                    if (condition)
                    {
                        Local();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task UsedAtMethodLevel_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Local()
                    {
                    }

                    Local();
                }
            }
            """);
    }

    [Test]
    public async Task NestedDeclaration_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    if (condition)
                    {
                        void Local()
                        {
                        }

                        Local();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoLocalFunctions_ReportEach()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void {|FXL0103:First|}()
                    {
                    }

                    void {|FXL0103:Second|}()
                    {
                    }

                    if (condition)
                    {
                        First();
                        Second();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GenericLocalFunction_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run(bool condition)
                {
                    void {|FXL0103:Local|}<T>(T input)
                    {
                        System.Console.WriteLine(input);
                    }

                    if (condition)
                    {
                        Local("value");
                    }
                }
            }
            """);
    }
}

