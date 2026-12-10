// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RegexWithoutTimeoutAnalyzerTests
    : BaseDiagnosticTests<RegexWithoutTimeoutAnalyzer>
{
    [Test]
    public async Task UnboundedWildcardConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return [|new Regex(".*abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task NestedQuantifierConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return [|new Regex("(a+)+")|];
                }
            }
            """);
    }

    [Test]
    public async Task BackreferenceConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return [|new Regex(@"(a)\1")|];
                }
            }
            """);
    }

    [Test]
    public async Task NonConstantPattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process(string pattern)
                {
                    return [|new Regex(pattern)|];
                }
            }
            """);
    }

    [Test]
    public async Task LiteralPattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return new Regex("abc");
                }
            }
            """);
    }

    [Test]
    public async Task LiteralAlternation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return new Regex("abc|def");
                }
            }
            """);
    }

    [Test]
    public async Task BoundedWildcard_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return new Regex(".{0,100}");
                }
            }
            """);
    }

    [Test]
    public async Task Timeout_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return new Regex(".*abc", RegexOptions.None, TimeSpan.FromSeconds(1));
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodWithUnboundedWildcard_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|Regex.IsMatch(value, ".*abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethodWithLiteral_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return Regex.IsMatch(value, "abc");
                }
            }
            """);
    }

    [Test]
    public async Task MultipleDangerousPatterns_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public void Process(string value)
                {
                    var first = [|new Regex(".*abc")|];
                    var second = [|Regex.Match(value, "(a+)+")|];
                }
            }
            """);
    }

    [Test]
    public async Task EmptyPattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return new Regex("");
                }
            }
            """);
    }

    [Test]
    public async Task StaticIsMatchOnOtherType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class OtherRegex
            {
                public static bool IsMatch(string value, string pattern) => false;
            }

            public class Program
            {
                public bool Process(string value)
                {
                    return OtherRegex.IsMatch(value, ".*abc");
                }
            }
            """);
    }
}

