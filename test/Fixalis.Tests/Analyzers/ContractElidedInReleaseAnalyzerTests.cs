// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ContractElidedInReleaseAnalyzerTests
    : BaseDiagnosticTests<ContractElidedInReleaseAnalyzer>
{
    [Test]
    public async Task ContractRequires_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    [|Contract.Requires(value > 0)|];
                }
            }
            """);
    }

    [Test]
    public async Task ContractEnsures_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    [|Contract.Ensures(value > 0)|];
                }
            }
            """);
    }

    [Test]
    public async Task ContractInvariant_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    [|Contract.Invariant(value > 0)|];
                }
            }
            """);
    }

    [Test]
    public async Task ContractAssert_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    [|Contract.Assert(value > 0)|];
                }
            }
            """);
    }

    [Test]
    public async Task ContractAssume_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    [|Contract.Assume(value > 0)|];
                }
            }
            """);
    }

    [Test]
    public async Task NonContractCall_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task ContractTypeInOtherNamespace_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Other
            {
                public static class Contract
                {
                    public static void Requires(bool condition)
                    {
                    }
                }
            }

            namespace Example
            {
                public static class Program
                {
                    public static void Process(int value)
                    {
                        Other.Contract.Requires(value > 0);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task UnrelatedMethodName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public static class Validator
            {
                public static void Requires(bool condition)
                {
                }
            }

            public static class Program
            {
                public static void Process(int value)
                {
                    Validator.Requires(value > 0);
                }
            }
            """);
    }

    [Test]
    public async Task ContractCallInNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Outer
            {
                public static class Inner
                {
                    public static void Process(int value)
                    {
                        [|Contract.Requires(value > 0)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleContractCalls_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    [|Contract.Requires(value > 0)|];
                    [|Contract.Ensures(value > 0)|];
                }
            }
            """);
    }

    [Test]
    public async Task ContractsFullDefinedInFile_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            #define CONTRACTS_FULL

            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    Contract.Requires(value > 0);
                }
            }
            """);
    }

    [Test]
    public async Task ContractsFullDefinedInCompilation_NoDiagnostic()
    {
        const string source = """
            using System.Diagnostics.Contracts;

            namespace Example;

            public static class Program
            {
                public static void Process(int value)
                {
                    Contract.Requires(value > 0);
                }
            }
            """;

        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest)
            .WithPreprocessorSymbols("CONTRACTS_FULL");
        var tree = CSharpSyntaxTree.ParseText(source, parseOptions);
        var references = CompilationReferences.Runnable
            .Append(MetadataReference.CreateFromFile(
                typeof(System.Diagnostics.Contracts.Contract).Assembly.Location));
        var compilation = CSharpCompilation.Create(
            "ContractsFullTest",
            [tree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var diagnostics = await compilation
            .WithAnalyzers([new ContractElidedInReleaseAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        await Assert.That(diagnostics.Where(static d => d.Id == "FXL0036")).IsEmpty();
    }
}

