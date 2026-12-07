// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.CodeFixes;

[NotInParallel]
[InheritsTests]
public sealed class MakeDynamicAccessSafeCodeFixTests
    : BaseCodeFixTests<DynamicMemberAccessWillFailAnalyzer, MakeDynamicAccessSafeCodeFix>
{
    [Test]
    public async Task UseConcreteType_ReplacesDynamicDeclaration()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    [|value.Missing|]();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    value.Missing();
                }
            }
            """);
    }

    [Test]
    public async Task GuardWithTryCatch_WrapsBlindAccess()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    [|value.Missing|]();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.Missing();
                    }
                    catch (global::Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConcreteTypeFix_AffectsAllUsages()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    [|value.Missing|]();
                    [|value.OtherMissing|]();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    value.Missing();
                    value.OtherMissing();
                }
            }
            """);
    }

    [Test]
    public async Task BatchGuardWithTryCatch()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestBatchCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    [|value.First|]();
                    [|value.Second|]();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.First();
                    }
                    catch (global::Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                    {
                    }
                    try
                    {
                        value.Second();
                    }
                    catch (global::Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NoConcreteTypeFix_ForDynamicInitializer()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value = GetDynamic();
                    [|value.Missing|]();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value = GetDynamic();
                    try
                    {
                        value.Missing();
                    }
                    catch (global::Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConditionalAccess_ConcreteTypeFix()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value?[|.Missing|]();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    value?.Missing();
                }
            }
            """);
    }

    [Test]
    public async Task KnownFailureInsideTry_OnlyConcreteTypeFix()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    try
                    {
                        [|value.Missing|]();
                    }
                    catch
                    {
                    }
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    try
                    {
                        value.Missing();
                    }
                    catch
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task DynamicLocalWithoutInitializer_GuardFix()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value;
                    value = GetDynamic();
                    [|value.Missing|]();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value;
                    value = GetDynamic();
                    try
                    {
                        value.Missing();
                    }
                    catch (global::Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NoDiagnostic_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
                public int Add(int left, int right) => left + right;
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Add(1, 2);
                }
            }
            """);
    }
}

