// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class EmptyStringAllocationAnalyzerTests
    : BaseDiagnosticTests<EmptyStringAllocationAnalyzer>
{
    [Test]
    public async Task EmptyString_NewCharArrayZero_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return [|new string(new char[0])|];
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_ArrayEmpty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return [|new string(Array.Empty<char>())|];
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_ReadOnlySpanEmpty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return [|new string(ReadOnlySpan<char>.Empty)|];
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_EmptyArrayInitializer_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return [|new string(new char[] { })|];
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_InLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Func<string> factory = () => [|new string(Array.Empty<char>())|];
                    _ = factory;
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_NonEmptyCharArray_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return new string(new char[] { 'a' });
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_CharCountConstructor_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return new string('a', 3);
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_NonEmptySizedArray_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return new string(new char[1]);
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_ObjectCreation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public object Create()
                {
                    return new object();
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_NullCharArray_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public string Create()
                {
                    return new string((char[])null!);
                }
            }
            """);
    }

    [Test]
    public async Task EmptyString_MultipleEmptyAllocations_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    string first = [|new string(new char[0])|];
                    string second = [|new string(Array.Empty<char>())|];
                    string third = [|new string(ReadOnlySpan<char>.Empty)|];
                    _ = first;
                    _ = second;
                    _ = third;
                }
            }
            """);
    }
}

