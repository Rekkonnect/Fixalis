// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnusedParameterChainAnalyzerTests
    : BaseDiagnosticTests<UnusedParameterChainAnalyzer>
{
    [Test]
    public async Task ThreeLevelChain_ReportsOnlyTheLinkIntoTheNeverReadParameter()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Handler
            {
                public void Run() => First(1);

                public void First(int first) => Second(first);

                public void Second(int {|FXL0096:second|}) => Third(second);

                public void Third(int third)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NamedArgument_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Handler
            {
                public void First(int {|FXL0096:first|}) => Second(second: first);

                public void Second(int second)
                {
                }
            }
            """);
    }

    [Test]
    public async Task PlainUnusedParameter_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Handler
            {
                public void Third(int third)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ForwarderUsedForItsValue_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Handler
            {
                public void First(int first)
                {
                    _ = first;
                    Second(first);
                }

                public void Second(int second)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ForwarderReadTwice_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Handler
            {
                public void First(int first)
                {
                    Second(first);
                    Second(first);
                }

                public void Second(int second)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ForwarderIsOverride_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Apply(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Apply(int {|FXL0096:value|}) => Consume(value);

                private void Consume(int consumed)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NeverReadParameterCannotBeRemoved_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Apply(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Apply(int value)
                {
                }

                public void Run(int runValue) => Apply(runValue);
            }

            public class Forwarders
            {
                public void WithParams(int[] values) => TakeAll(values);

                public void TakeAll(params int[] items)
                {
                }

                public void WithIn(in int value) => TakeIn(value);

                public void TakeIn(in int item)
                {
                }

                public void WithGeneric(int value) => TakeGeneric(value);

                public void TakeGeneric<T>(T item)
                {
                }

                public void WithLocalFunction(int value)
                {
                    void TakeLocal(int item)
                    {
                    }

                    TakeLocal(value);
                }
            }

            public static class Extensions
            {
                public static void Forward(this int value) => Use(value);

                public static void Use(this int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceImplementationReceivingParameter_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public interface IHandler
            {
                int Value { get; }

                void Second(int second);
            }

            public class Handler : IHandler
            {
                public int Value => 0;

                public void First(int first) => Second(first);

                public void Second(int second)
                {
                }
            }

            public class OtherHandler
            {
                public void Chain(int {|FXL0096:chain|}) => Helper(chain);

                public void Helper(int helper)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ForwardingIntoConstructor_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Target
            {
                public Target(int value)
                {
                }
            }

            public class Handler
            {
                public void First(int first)
                {
                    _ = new Target(first);
                }
            }
            """);
    }

    [Test]
    public async Task NameOfOnly_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Handler
            {
                public void First(int first) => Console.WriteLine(nameof(first));
            }
            """);
    }

    [Test]
    public async Task TwoIndependentChains_ReportBothLinks()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class FirstHandler
            {
                public void First(int {|FXL0096:first|}) => Second(first);

                public void Second(int second)
                {
                }
            }

            public class SecondHandler
            {
                public void First(int {|FXL0096:first|}) => Second(first);

                public void Second(int second)
                {
                }
            }
            """);
    }

    /// <summary>
    /// Evidence for the span the rule reports. The reported parameter is read, so
    /// neither the compiler nor a build-time toolchain analyzer can report it;
    /// <c>docs/rules/FXL0096.md</c> records the <c>dotnet build</c> probe that
    /// shows a never-read parameter is silent there too.
    /// </summary>
    [Test]
    public async Task NoBuildTimeToolchainDiagnosticCoversTheReportedSpan()
    {
        const string source =
            """
            namespace Example;

            public class Handler
            {
                public void Run() => First(1);

                public void First(int first) => Second(first);

                public void Second(int second) => Third(second);

                public void Third(int third)
                {
                }
            }
            """;

        var compilation = BaseCompilationBasedTests.CreateCSharpCompilation(
            source,
            CancellationToken.None,
            out var tree);

        var compilerDiagnostics = compilation.GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
            .Where(diagnostic => diagnostic.Location.SourceTree == tree)
            .ToList();

        await Assert.That(compilerDiagnostics).IsEmpty();

        var diagnostics = await compilation
            .WithAnalyzers([new UnusedParameterChainAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        var reported = diagnostics
            .Where(static diagnostic => diagnostic.Id == "FXL0096")
            .ToList();

        await Assert.That(reported.Count).IsEqualTo(1);

        var reportedSpan = reported[0].Location.SourceSpan;
        var reportedParameter = tree.GetRoot()
            .DescendantNodes()
            .OfType<ParameterSyntax>()
            .Single(parameter => parameter.Identifier.Span == reportedSpan);

        // The reported parameter is read inside its own body, which is why no
        // diagnostic that reports a never-read parameter can occupy this span.
        await Assert.That(reportedParameter.Identifier.ValueText).IsEqualTo("second");
        await Assert.That(
            reportedParameter.FirstAncestorOrSelf<MethodDeclarationSyntax>()!
                .DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Any(identifier => identifier.Identifier.ValueText == "second"))
            .IsTrue();
    }
}

