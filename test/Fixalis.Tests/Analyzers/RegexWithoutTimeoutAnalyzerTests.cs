// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RegexWithoutTimeoutAnalyzerTests
    : BaseDiagnosticTests<RegexWithoutTimeoutAnalyzer>
{
    [Test]
    public async Task RegexConstructor_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return [|new Regex("abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task RegexConstructorWithTimeout_NoDiagnostics()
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
                    return new Regex("abc", RegexOptions.None, TimeSpan.FromSeconds(1));
                }
            }
            """);
    }

    [Test]
    public async Task RegexConstructorWithOptions_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Regex Process()
                {
                    return [|new Regex("abc", RegexOptions.IgnoreCase)|];
                }
            }
            """);
    }

    [Test]
    public async Task RegexIsMatch_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return [|Regex.IsMatch(value, "abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task RegexIsMatchWithTimeout_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return Regex.IsMatch(value, "abc", RegexOptions.None, TimeSpan.FromSeconds(1));
                }
            }
            """);
    }

    [Test]
    public async Task RegexMatch_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Match Process(string value)
                {
                    return [|Regex.Match(value, "abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task RegexReplace_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public string Process(string value)
                {
                    return [|Regex.Replace(value, "abc", "def")|];
                }
            }
            """);
    }

    [Test]
    public async Task RegexSplit_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public string[] Process(string value)
                {
                    return [|Regex.Split(value, "abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task RegexConstructorInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public Func<Regex> Process()
                {
                    return () => [|new Regex("abc")|];
                }
            }
            """);
    }

    [Test]
    public async Task MultipleRegexUsages_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public void Process(string value)
                {
                    var regex = [|new Regex("abc")|];
                    var match = [|Regex.IsMatch(value, "def")|];
                }
            }
            """);
    }

    [Test]
    public async Task CustomRegexLikeClass_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return CustomRegex.IsMatch(value, "abc");
                }
            }

            public static class CustomRegex
            {
                public static bool IsMatch(string value, string pattern) => true;
            }
            """);
    }

    [Test]
    public async Task CustomRegexConstructor_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public CustomRegex Process()
                {
                    return new CustomRegex("abc");
                }
            }

            public class CustomRegex
            {
                public CustomRegex(string pattern)
                {
                }
            }
            """);
    }

    [Test]
    public async Task CustomRegexIsMatch_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public bool Process(string value)
                {
                    return CustomRegex.IsMatch(value, "abc");
                }
            }

            public static class CustomRegex
            {
                public static bool IsMatch(string value, string pattern) => true;
            }
            """);
    }

    [Test]
    public async Task RegexMatches_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Text.RegularExpressions;

            namespace Example;

            public class Program
            {
                public MatchCollection Process(string value)
                {
                    return [|Regex.Matches(value, "abc")|];
                }
            }
            """);
    }
}

