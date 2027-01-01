// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class PrimaryConstructorCaptureAnalyzerTests
    : BaseDiagnosticTests<PrimaryConstructorCaptureAnalyzer>
{
    [Test]
    public async Task ExpressionBodiedProperty_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                public int Value => {|FXL0097:value|};
            }
            """);
    }

    [Test]
    public async Task MethodBody_Reports()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                public int Get() => {|FXL0097:value|} + 1;
            }
            """);
    }

    [Test]
    public async Task ShadowingParameter_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                public void Use(int value)
                {
                    System.Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task Record_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Program(int Value)
            {
                public int Twice => Value * 2;
            }
            """);
    }

    [Test]
    public async Task NameOf_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                public string Name() => nameof(value);
            }
            """);
    }

    [Test]
    public async Task Initializer_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                private readonly int _stored = value;

                public int Stored { get; } = value;
            }
            """);
    }

    [Test]
    public async Task TwoParameters_ReportEach()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program(int first, int second)
            {
                public int First => {|FXL0097:first|};

                public int Second => {|FXL0097:second|};
            }
            """);
    }
}

