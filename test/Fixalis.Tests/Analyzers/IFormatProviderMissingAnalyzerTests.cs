// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class IFormatProviderMissingAnalyzerTests
    : BaseDiagnosticTests<IFormatProviderMissingAnalyzer>
{
    [Test]
    public async Task Int32ToString_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(int value)
                {
                    return [|value.ToString()|];
                }
            }
            """);
    }

    [Test]
    public async Task DoubleToString_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(double value)
                {
                    return [|value.ToString()|];
                }
            }
            """);
    }

    [Test]
    public async Task ToStringWithFormat_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(int value)
                {
                    return [|value.ToString("N2")|];
                }
            }
            """);
    }

    [Test]
    public async Task ToStringWithProvider_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(int value)
                {
                    return value.ToString("N2", CultureInfo.InvariantCulture);
                }
            }
            """);
    }

    [Test]
    public async Task Int32Parse_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public int Process(string value)
                {
                    return [|int.Parse(value)|];
                }
            }
            """);
    }

    [Test]
    public async Task Int32ParseWithProvider_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public int Process(string value)
                {
                    return int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
                }
            }
            """);
    }

    [Test]
    public async Task DoubleParse_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public double Process(string value)
                {
                    return [|double.Parse(value)|];
                }
            }
            """);
    }

    [Test]
    public async Task DateTimeParse_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public DateTime Process(string value)
                {
                    return [|DateTime.Parse(value)|];
                }
            }
            """);
    }

    [Test]
    public async Task StringFormat_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(int value)
                {
                    return [|string.Format("{0}", value)|];
                }
            }
            """);
    }

    [Test]
    public async Task StringFormatWithProvider_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(int value)
                {
                    return string.Format(CultureInfo.InvariantCulture, "{0}", value);
                }
            }
            """);
    }

    [Test]
    public async Task StringFormatWithCultureInfo_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(int value)
                {
                    return string.Format(CultureInfo.CurrentCulture, "{0}", value);
                }
            }
            """);
    }

    [Test]
    public async Task CustomTypeToString_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(CustomType value)
                {
                    return value.ToString();
                }
            }

            public class CustomType
            {
            }
            """);
    }

    [Test]
    public async Task CustomTypeParse_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public CustomType Process(string value)
                {
                    return CustomType.Parse(value);
                }
            }

            public class CustomType
            {
                public static CustomType Parse(string value) => new();
            }
            """);
    }

    [Test]
    public async Task CustomTypeToStringWithProvider_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(CustomType value)
                {
                    return value.ToString(CultureInfo.InvariantCulture);
                }
            }

            public class CustomType
            {
                public string ToString(IFormatProvider provider) => string.Empty;
            }
            """);
    }

    [Test]
    public async Task DateTimeToStringWithProvider_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public string Process(DateTime value)
                {
                    return value.ToString("O", CultureInfo.InvariantCulture);
                }
            }
            """);
    }

    [Test]
    public async Task ToStringInLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public Func<int, string> Process()
                {
                    return value => [|value.ToString()|];
                }
            }
            """);
    }

    [Test]
    public async Task MultipleFormats_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                    var a = [|value.ToString()|];
                    var b = [|value.ToString("N2")|];
                }
            }
            """);
    }

    [Test]
    public async Task DecimalParse_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public decimal Process(string value)
                {
                    return [|decimal.Parse(value)|];
                }
            }
            """);
    }

    [Test]
    public async Task GuidParse_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Globalization;

            namespace Example;

            public class Program
            {
                public Guid Process(string value)
                {
                    return Guid.Parse(value);
                }
            }
            """);
    }
}

