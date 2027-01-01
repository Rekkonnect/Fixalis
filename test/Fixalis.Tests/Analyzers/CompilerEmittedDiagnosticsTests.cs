// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Analyzers.DiagnosticReporting;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using System.Collections.Immutable;

namespace Fixalis.Tests.Analyzers;

/// <summary>
/// Pins what the pinned toolchain emits for the shapes recorded in
/// <c>docs/product/compiler-coverage-2026-12-25.md</c>. The analyzer attached to
/// the markup tests is a no-op, so every expected diagnostic comes from the
/// compiler and not from Fixalis.
/// </summary>
public sealed class CompilerEmittedDiagnosticsTests
{
    private static readonly ImmutableArray<DiagnosticAnalyzer> FixalisAnalyzers =
    [
        .. typeof(FixalisDiagnosticAnalyzer).Assembly
            .GetTypes()
            .Where(static t => !t.IsAbstract && typeof(DiagnosticAnalyzer).IsAssignableFrom(t))
            .OrderBy(static t => t.FullName, StringComparer.Ordinal)
            .Select(static t => (DiagnosticAnalyzer)Activator.CreateInstance(t)!)
    ];

    private readonly CSharpAnalyzerTest<NoOpAnalyzer, DefaultVerifier> _test = new()
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
    };

    public CompilerEmittedDiagnosticsTests()
    {
        // The harness compiles with documentation comments enabled, which turns
        // on CS1591 for every public member in a snippet. It is noise about the
        // fixture, not about the shape under test.
        _test.DisabledDiagnostics.Add("CS1591");
    }

    [Test]
    public async Task DefaultInterfaceImplementation_OnNetFramework_EmitsCS8701()
    {
        _test.ReferenceAssemblies = ReferenceAssemblies.NetFramework.Net472.Default;
        _test.CompilerDiagnostics = CompilerDiagnostics.Errors;

        await _test.TestCodeAsync(
            """
            namespace Example;

            public interface IService
            {
                void {|CS8701:Run|}()
                {
                }
            }
            """);
    }

    [Test]
    public async Task UninitializedNonNullableProperty_EmitsCS8618()
    {
        _test.CompilerDiagnostics = CompilerDiagnostics.Warnings;

        await _test.TestCodeAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public string {|CS8618:Value|} { get; set; }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullOnAssigningMethod_SuppressesCS8618()
    {
        _test.CompilerDiagnostics = CompilerDiagnostics.Warnings;

        await _test.TestCodeAsync(
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                [MemberNotNull(nameof(Value))]
                private void Initialize()
                {
                    Value = string.Empty;
                }

                public string Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task RedundantNullCheck_EmitsNoToolchainDiagnostic()
    {
        _test.CompilerDiagnostics = CompilerDiagnostics.Warnings;

        await _test.TestCodeAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if (value == null)
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task EnumeratorCancellationOnTokenParameter_EmitsNothing()
    {
        _test.CompilerDiagnostics = CompilerDiagnostics.Warnings;

        await _test.TestCodeAsync(
            """
            #nullable enable

            using System.Collections.Generic;
            using System.Runtime.CompilerServices;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> GetItems(
                    [EnumeratorCancellation] CancellationToken cancellationToken)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """);
    }

    [Test]
    public async Task DefaultInterfaceImplementation_EmitsNoFixalisDiagnostic()
    {
        var diagnostics = await RunFixalisAnalyzersAsync(
            ReferenceAssemblies.NetFramework.Net472.Default,
            """
            namespace Example;

            public interface IService
            {
                void Run()
                {
                }
            }
            """);

        await Assert.That(diagnostics.Where(static d => d.Id.StartsWith("FXL", StringComparison.Ordinal)))
            .IsEmpty();
    }

    [Test]
    public async Task EnumeratorCancellationOnNonTokenParameter_EmitsCS8424()
    {
        _test.CompilerDiagnostics = CompilerDiagnostics.Warnings;
        _test.ExpectedDiagnostics.Add(
            DiagnosticResult.CompilerWarning("CS8424")
                .WithSpan(12, 10, 12, 32)
                .WithArguments("value"));

        await _test.TestCodeAsync(
            """
            #nullable enable

            using System.Collections.Generic;
            using System.Runtime.CompilerServices;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> GetItems(
                    [EnumeratorCancellation] int value)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """);
    }

    private static async Task<ImmutableArray<Diagnostic>> RunFixalisAnalyzersAsync(
        ReferenceAssemblies referenceAssemblies,
        string source)
    {
        var references = await referenceAssemblies.ResolveAsync(
            LanguageNames.CSharp,
            CancellationToken.None);

        var compilation = CSharpCompilation.Create(
            "Coverage",
            [CSharpSyntaxTree.ParseText(source)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return await compilation
            .WithAnalyzers(FixalisAnalyzers)
            .GetAnalyzerDiagnosticsAsync();
    }
}

