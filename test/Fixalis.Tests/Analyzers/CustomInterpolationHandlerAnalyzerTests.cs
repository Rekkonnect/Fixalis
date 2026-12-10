// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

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
            public struct [|MissingConstructorHandler|]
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
            public struct [|MissingAppendLiteralHandler|]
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
            public struct [|MissingAppendFormattedHandler|]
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
            public struct [|NonIntegerConstructorHandler|]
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
            public struct [|NonStringAppendLiteralHandler|]
            {
                public NonStringAppendLiteralHandler(int literalLength, int formattedCount) { }

                public void AppendLiteral(object value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }

    [Test]
    public async Task HandlerWithoutMembers_ReportsOnlyOnce()
    {
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct [|EmptyHandler|]
            {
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
                public struct [|NestedHandler|]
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
        await TestCodeAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            [InterpolatedStringHandler]
            public struct [|FirstHandler|]
            {
                public FirstHandler(int literalLength, int formattedCount) { }
            }

            [InterpolatedStringHandler]
            public struct [|SecondHandler|]
            {
                public void AppendLiteral(string value) { }

                public void AppendFormatted<T>(T value) { }
            }
            """);
    }
}

