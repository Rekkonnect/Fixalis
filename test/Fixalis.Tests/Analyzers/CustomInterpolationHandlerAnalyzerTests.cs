// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CustomInterpolationHandlerAnalyzerTests
    : BaseDiagnosticTests<CustomInterpolationHandlerAnalyzer>
{
    [Test]
    public async Task CompleteHandler_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct CompleteHandler
            {
                public CompleteHandler(int literalLength, int formattedCount) { }

                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }

                public void AppendFormatted(string value, int alignment) { }
            }
            """);
    }

    [Test]
    public async Task MissingConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|FXL0075:MissingConstructorHandler|}
            {
                public MissingConstructorHandler(int literalLength) { }

                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task MissingAppendLiteral_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|FXL0114:MissingAppendLiteralHandler|}
            {
                public MissingAppendLiteralHandler(int literalLength, int formattedCount) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task MissingAppendFormatted_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|FXL0115:MissingAppendFormattedHandler|}
            {
                public MissingAppendFormattedHandler(int literalLength, int formattedCount) { }

                public void AppendLiteral(string value) { }
            }
            """);
    }

    [Test]
    public async Task NonIntegerConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|FXL0075:NonIntegerConstructorHandler|}
            {
                public NonIntegerConstructorHandler(int literalLength, string formattedCount) { }

                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task NonStringAppendLiteral_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|FXL0114:NonStringAppendLiteralHandler|}
            {
                public NonStringAppendLiteralHandler(int literalLength, int formattedCount) { }

                public void AppendLiteral(object value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task HandlerWithoutMembers_ReportsEveryMissingRule()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0075", DiagnosticSeverity.Warning).WithLocation(0));
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0114", DiagnosticSeverity.Warning).WithLocation(0));
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0115", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|#0:EmptyHandler|}
            {
            }
            """);
    }

    [Test]
    public async Task MissingConstructor_ReportsFXL0075()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0075", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|#0:Handler|}
            {
                public Handler(int literalLength) { }

                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task MissingAppendLiteral_ReportsFXL0114()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0114", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|#0:Handler|}
            {
                public Handler(int literalLength, int formattedCount) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task MissingAppendFormatted_ReportsFXL0115()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0115", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|#0:Handler|}
            {
                public Handler(int literalLength, int formattedCount) { }

                public void AppendLiteral(string value) { }
            }
            """);
    }

    [Test]
    public async Task TypeWithoutAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public struct HandlerLookalike
            {
                public HandlerLookalike(int literalLength, int formattedCount) { }

                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task InheritedAppendMethods_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            public class HandlerBase
            {
                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }
            }

            [InterpolatedStringHandler]
            public class InheritedHandler : HandlerBase
            {
                public InheritedHandler(int literalLength, int formattedCount) { }
            }
            """);
    }

    [Test]
    public async Task NestedIncompleteHandler_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Container
            {
                [InterpolatedStringHandler]
                public struct {|FXL0115:NestedHandler|}
                {
                    public NestedHandler(int literalLength, int formattedCount) { }

                    public void AppendLiteral(string value) { }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleIncompleteHandlers_ReportDiagnostics()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0114", DiagnosticSeverity.Warning).WithLocation(0));
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0115", DiagnosticSeverity.Warning).WithLocation(0));
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0075", DiagnosticSeverity.Warning).WithLocation(1));

        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct {|#0:FirstHandler|}
            {
                public FirstHandler(int literalLength, int formattedCount) { }
            }

            [InterpolatedStringHandler]
            public struct {|#1:SecondHandler|}
            {
                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }
}

