// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class LongAnonymousMethodBodyAnalyzerTests
    : BaseDiagnosticTests<LongAnonymousMethodBodyAnalyzer>
{
    [Test]
    public async Task FiveStatementBody_Reports()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = delegate (int factor) [|{
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    }|];
                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task ConfiguredLowerThreshold_Reports()
    {
        UseEditorConfig(
            """
            root = true

            [*.cs]
            Fixalis_long_body_line_threshold = 2
            """);

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = delegate (int factor) [|{
                        int first = factor;
                        int second = factor + 1;
                        return first + second;
                    }|];
                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task FourStatementBody_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = delegate (int factor)
                    {
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        return first + second + third;
                    };
                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task OneStatementBody_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = delegate (int factor)
                    {
                        return factor;
                    };
                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task ConfiguredHigherThreshold_NoDiagnostic()
    {
        UseEditorConfig(
            """
            root = true

            [*.cs]
            Fixalis_long_body_line_threshold = 10
            """);

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = delegate (int factor)
                    {
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    };
                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task AnonymousMethodInFieldInitializer_Reports()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private static readonly Func<int, int> Square = delegate (int factor) [|{
                    int first = factor;
                    int second = factor + 1;
                    int third = factor + 2;
                    int fourth = factor + 3;
                    return first + second + third + fourth;
                }|];
            }
            """);
    }

    [Test]
    public async Task TwoAnonymousMethods_ReportEach()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> first = delegate (int factor) [|{
                        int a = factor;
                        int b = factor + 1;
                        int c = factor + 2;
                        int d = factor + 3;
                        return a + b + c + d;
                    }|];
                    Func<int, int> second = delegate (int factor) [|{
                        int a = factor;
                        int b = factor + 1;
                        int c = factor + 2;
                        int d = factor + 3;
                        return a + b + c + d;
                    }|];
                    Console.WriteLine(first(1) + second(2));
                }
            }
            """);
    }

    private void UseEditorConfig(string content)
    {
        Test.TestState.AnalyzerConfigFiles.Add(("/.editorconfig", content));
    }
}

