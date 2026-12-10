// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class DefaultInterfaceMethodNotSupportedAnalyzerTests
    : BaseDiagnosticTests<DefaultInterfaceMethodNotSupportedAnalyzer>
{
    [Test]
    public async Task DefaultInterfaceMethod_ReportsDiagnostic()
    {
        Test.ReferenceAssemblies = ReferenceAssemblies.NetFramework.Net472.Default;
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IService
            {
                void [|Run|]()
                {
                    Console.WriteLine("run");
                }
            }
            """);
    }

    [Test]
    public async Task StaticInterfaceMethod_ReportsDiagnostic()
    {
        Test.ReferenceAssemblies = ReferenceAssemblies.NetFramework.Net472.Default;
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IService
            {
                static void [|Log|]()
                {
                    Console.WriteLine("log");
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedDefaultInterfaceMethod_ReportsDiagnostic()
    {
        Test.ReferenceAssemblies = ReferenceAssemblies.NetFramework.Net472.Default;
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        await TestCodeAsync(
            """
            namespace Example;

            public interface IService
            {
                int [|Compute|]() => 42;
            }
            """);
    }

    [Test]
    public async Task DefaultInterfaceMethodOnModernRuntime_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IService
            {
                void Run()
                {
                    Console.WriteLine("run");
                }
            }
            """);
    }

    [Test]
    public async Task ClassMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Service
            {
                public void Run()
                {
                    Console.WriteLine("run");
                }
            }
            """);
    }

    [Test]
    public async Task AbstractInterfaceMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public interface IService
            {
                void Run();
            }
            """);
    }

    [Test]
    public async Task ExternInterfaceMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Runtime.InteropServices;

            namespace Example;

            public interface INative
            {
                [DllImport("kernel32")]
                static extern void Beep();
            }
            """);
    }

    [Test]
    public async Task DefaultInterfaceMethodInNestedInterface_ReportsDiagnostic()
    {
        Test.ReferenceAssemblies = ReferenceAssemblies.NetFramework.Net472.Default;
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IOuter
            {
                public interface IInner
                {
                    void [|Run|]()
                    {
                        Console.WriteLine("run");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoDefaultInterfaceMethods_ReportsDiagnostics()
    {
        Test.ReferenceAssemblies = ReferenceAssemblies.NetFramework.Net472.Default;
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IService
            {
                void [|Run|]()
                {
                    Console.WriteLine("run");
                }

                void [|Stop|]()
                {
                    Console.WriteLine("stop");
                }
            }
            """);
    }
}





