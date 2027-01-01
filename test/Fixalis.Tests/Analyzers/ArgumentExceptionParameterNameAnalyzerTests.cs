// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ArgumentExceptionParameterNameAnalyzerTests
    : BaseDiagnosticTests<ArgumentExceptionParameterNameAnalyzer>
{
    [Test]
    public async Task MissingParamName_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    throw new [|ArgumentException|]("bad value");
                }
            }
            """);
    }

    [Test]
    public async Task StringLiteralParamName_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    throw new ArgumentException("bad value", [|"value"|]);
                }
            }
            """);
    }

    [Test]
    public async Task NamedParamNameArgument_ReportsOnArgument()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    throw new ArgumentException(message: "bad value", [|paramName: "value"|]);
                }
            }
            """);
    }

    [Test]
    public async Task NameofParamName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    throw new ArgumentException("bad value", nameof(value));
                }
            }
            """);
    }

    [Test]
    public async Task ParameterReferenceParamName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value, string parameterName)
                {
                    throw new ArgumentException("bad value", parameterName);
                }
            }
            """);
    }

    [Test]
    public async Task NameofLocalVariable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    var local = value;
                    throw new ArgumentException("bad value", [|nameof(local)|]);
                }
            }
            """);
    }

    [Test]
    public async Task ArgumentNullExceptionLiteral_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(string? value)
                {
                    throw new ArgumentNullException([|"value"|]);
                }
            }
            """);
    }

    [Test]
    public async Task ArgumentOutOfRangeExceptionNameof_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }
            }
            """);
    }

    [Test]
    public async Task NonArgumentException_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    throw new InvalidOperationException("bad state");
                }
            }
            """);
    }

    [Test]
    public async Task ArgumentExceptionVariableName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(string parameterName)
                {
                    throw new ArgumentException("bad value", parameterName);
                }
            }
            """);
    }

    [Test]
    public async Task InLocalFunction_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    void ThrowIt()
                    {
                        throw new [|ArgumentException|]("bad value");
                    }

                    ThrowIt();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleConstructions_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    if (value < 0)
                    {
                        throw new [|ArgumentException|]("bad value");
                    }

                    if (value > 10)
                    {
                        throw new ArgumentOutOfRangeException([|"value"|]);
                    }
                }
            }
            """);
    }
}

