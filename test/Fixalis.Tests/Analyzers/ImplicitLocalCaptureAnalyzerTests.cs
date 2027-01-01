// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ImplicitLocalCaptureAnalyzerTests
    : BaseDiagnosticTests<ImplicitLocalCaptureAnalyzer>
{
    [Test]
    public async Task OptInEnabled_Reports()
    {
        UseEditorConfig();

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled()
                    {
                        return [|value|] * 2;
                    }

                    Console.WriteLine(Doubled());
                }
            }
            """);
    }

    [Test]
    public async Task SeveralReads_ReportOnce()
    {
        UseEditorConfig();

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled()
                    {
                        return [|value|] * 2 + value;
                    }

                    Console.WriteLine(Doubled());
                }
            }
            """);
    }

    [Test]
    public async Task OptInDisabled_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled()
                    {
                        return value * 2;
                    }

                    Console.WriteLine(Doubled());
                }
            }
            """);
    }

    [Test]
    public async Task NameofRead_NoDiagnostic()
    {
        UseEditorConfig();

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    string Name()
                    {
                        return nameof(value);
                    }

                    Console.WriteLine(Name());
                }
            }
            """);
    }

    [Test]
    public async Task ShadowingParameter_NoDiagnostic()
    {
        UseEditorConfig();

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    int Doubled(int value)
                    {
                        return value * 2;
                    }

                    Console.WriteLine(Doubled(value));
                }
            }
            """);
    }

    [Test]
    public async Task LocalFunctionInNestedBlock_Reports()
    {
        UseEditorConfig();

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value)
                {
                    if (value > 0)
                    {
                        int Doubled()
                        {
                            return [|value|] * 2;
                        }

                        Console.WriteLine(Doubled());
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoLocalFunctions_ReportEach()
    {
        UseEditorConfig();

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(int value, int factor)
                {
                    int Doubled()
                    {
                        return [|value|] * 2;
                    }

                    int Tripled()
                    {
                        return [|factor|] * 3;
                    }

                    Console.WriteLine(Doubled() + Tripled());
                }
            }
            """);
    }

    private void UseEditorConfig()
    {
        Test.TestState.AnalyzerConfigFiles.Add(
            ("/.editorconfig", """
                root = true

                [*.cs]
                Fixalis_warn_implicit_local_capture = true
                """));
    }
}

