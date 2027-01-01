// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class LocalFunctionNestingDepthAnalyzerTests
    : BaseDiagnosticTests<LocalFunctionNestingDepthAnalyzer>
{
    [Test]
    public async Task DepthZero_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0() { }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task DepthOne_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0()
                    {
                        void Level1() { }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task DepthTwo_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0()
                    {
                        void Level1()
                        {
                            void Level2() { }

                            Level2();
                        }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task SiblingLocalFunctions_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void First()
                    {
                        void FirstNested() { }

                        FirstNested();
                    }

                    void Second()
                    {
                        void SecondNested() { }

                        SecondNested();
                    }

                    First();
                    Second();
                }
            }
            """);
    }

    [Test]
    public async Task DepthThree_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0()
                    {
                        void Level1()
                        {
                            void Level2()
                            {
                                void [|Level3|]() { }

                                Level3();
                            }

                            Level2();
                        }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task DepthThreeInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Action outer = () =>
                    {
                        void Level0()
                        {
                            void Level1()
                            {
                                void Level2()
                                {
                                    void [|Level3|]() { }

                                    Level3();
                                }

                                Level2();
                            }

                            Level1();
                        }

                        Level0();
                    };

                    outer();
                }
            }
            """);
    }

    [Test]
    public async Task DepthThreeInAccessor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Value
                {
                    get
                    {
                        void Level0()
                        {
                            void Level1()
                            {
                                void Level2()
                                {
                                    void [|Level3|]() { }

                                    Level3();
                                }

                                Level2();
                            }

                            Level1();
                        }

                        Level0();
                        return 0;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoDeepChains_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void First()
                {
                    void Level0()
                    {
                        void Level1()
                        {
                            void Level2()
                            {
                                void [|Level3|]() { }

                                Level3();
                            }

                            Level2();
                        }

                        Level1();
                    }

                    Level0();
                }

                public void Second()
                {
                    void Level0()
                    {
                        void Level1()
                        {
                            void Level2()
                            {
                                void [|Level3|]() { }

                                Level3();
                            }

                            Level2();
                        }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task FourLevelChain_ReportsEachDeepFunction()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0()
                    {
                        void Level1()
                        {
                            void Level2()
                            {
                                void [|Level3|]()
                                {
                                    void [|Level4|]() { }

                                    Level4();
                                }

                                Level3();
                            }

                            Level2();
                        }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task ConfiguredZeroDepth_ReportsNestedFunction()
    {
        UseEditorConfig(
            """
            root = true

            [*.cs]
            Fixalis_max_local_function_nesting_depth = 0
            """);

        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0()
                    {
                        void [|Level1|]() { }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task ConfiguredHigherDepth_NoDiagnostics()
    {
        UseEditorConfig(
            """
            root = true

            [*.cs]
            Fixalis_max_local_function_nesting_depth = 3
            """);

        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0()
                    {
                        void Level1()
                        {
                            void Level2()
                            {
                                void Level3() { }

                                Level3();
                            }

                            Level2();
                        }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    [Test]
    public async Task ConfiguredInvalidDepth_FallsBackToDefault()
    {
        UseEditorConfig(
            """
            root = true

            [*.cs]
            Fixalis_max_local_function_nesting_depth = deep
            """);

        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    void Level0()
                    {
                        void Level1()
                        {
                            void Level2()
                            {
                                void [|Level3|]() { }

                                Level3();
                            }

                            Level2();
                        }

                        Level1();
                    }

                    Level0();
                }
            }
            """);
    }

    private void UseEditorConfig(string content)
    {
        Test.TestState.AnalyzerConfigFiles.Add(("/.editorconfig", content));
    }
}

