// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CanonicalBclConstantAnalyzerTests
    : BaseDiagnosticTests<CanonicalBclConstantAnalyzer>
{
    [Test]
    public async Task NewGuid_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid Create()
                {
                    return new {|FXL0061:Guid|}();
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanFromSecondsZero_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromSeconds({|FXL0116:0|});
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanFromMillisecondsZero_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromMilliseconds({|FXL0116:0|});
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanFromMinutesZero_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromMinutes({|FXL0116:0|});
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanFromHoursZero_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromHours({|FXL0116:0|});
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanFromDaysZero_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromDays({|FXL0116:0|});
                }
            }
            """);
    }

    [Test]
    public async Task DateTimeUnixEpoch_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Create()
                {
                    return new {|FXL0117:DateTime|}(1970, 1, 1);
                }
            }
            """);
    }

    [Test]
    public async Task NewArrayZeroLength_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int[] Create()
                {
                    return new {|FXL0118:int|}[0];
                }
            }
            """);
    }

    [Test]
    public async Task NewArrayZeroLength_InNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public class Nested
                {
                    public int[] Create()
                    {
                        return new {|FXL0118:int|}[0];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NewGuid_WithByteArguments_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid Create()
                {
                    return new Guid(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpan_FromTicksZero_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromTicks({|FXL0116:0|});
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpan_FromSecondsVariable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create(int seconds)
                {
                    return TimeSpan.FromSeconds(seconds);
                }
            }
            """);
    }

    [Test]
    public async Task DateTime_ThreeArgumentsWithKind_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Create()
                {
                    return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                }
            }
            """);
    }

    [Test]
    public async Task DateTime_FourArguments_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Create()
                {
                    return new DateTime(1970, 1, 1, 0, 0, 0);
                }
            }
            """);
    }

    [Test]
    public async Task JaggedArrayZeroLength_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int[][] Create()
                {
                    return new {|FXL0118:int|}[0][];
                }
            }
            """);
    }

    [Test]
    public async Task TwoDimensionalArrayNonEmpty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int[,] Create()
                {
                    return new int[2, 2];
                }
            }
            """);
    }

    [Test]
    public async Task NewGuid_NonZero_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid Create()
                {
                    return new Guid("00000000-0000-0000-0000-000000000001");
                }
            }
            """);
    }

    [Test]
    public async Task GuidEmpty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid Create()
                {
                    return Guid.Empty;
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanFromSecondsNonZero_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromSeconds(1);
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanFromSecondsNegative_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromSeconds(-1);
                }
            }
            """);
    }

    [Test]
    public async Task TimeSpanZero_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.Zero;
                }
            }
            """);
    }

    [Test]
    public async Task DateTimeNonEpoch_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Create()
                {
                    return new DateTime(2020, 1, 1);
                }
            }
            """);
    }

    [Test]
    public async Task DateTimeUnixEpochProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Create()
                {
                    return DateTime.UnixEpoch;
                }
            }
            """);
    }

    [Test]
    public async Task NewArrayNonEmpty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int[] Create()
                {
                    return new int[3];
                }
            }
            """);
    }

    [Test]
    public async Task ArrayEmpty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int[] Create()
                {
                    return Array.Empty<int>();
                }
            }
            """);
    }

    [Test]
    public async Task NewArrayInitializer_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int[] Create()
                {
                    return new[] { 1, 2, 3 };
                }
            }
            """);
    }

    [Test]
    public async Task MultipleCanonicalConstants_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Create()
                {
                    Guid first = new {|FXL0061:Guid|}();
                    TimeSpan second = TimeSpan.FromSeconds({|FXL0116:0|});
                    DateTime third = new {|FXL0117:DateTime|}(1970, 1, 1);
                    int[] fourth = new {|FXL0118:int|}[0];
                    _ = first;
                    _ = second;
                    _ = third;
                    _ = fourth;
                }
            }
            """);
    }

    [Test]
    public async Task NewGuid_ReportsFXL0061()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0061", DiagnosticSeverity.Info).WithLocation(0));

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid Create()
                {
                    return new {|#0:Guid|}();
                }
            }
            """);
    }

    [Test]
    public async Task ZeroTimeSpan_ReportsFXL0116()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0116", DiagnosticSeverity.Info).WithLocation(0));

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Create()
                {
                    return TimeSpan.FromSeconds({|#0:0|});
                }
            }
            """);
    }

    [Test]
    public async Task UnixEpoch_ReportsFXL0117()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0117", DiagnosticSeverity.Info).WithLocation(0));

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Create()
                {
                    return new {|#0:DateTime|}(1970, 1, 1);
                }
            }
            """);
    }

    [Test]
    public async Task EmptyArray_ReportsFXL0118()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0118", DiagnosticSeverity.Info).WithLocation(0));

        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int[] Create()
                {
                    return new {|#0:int|}[0];
                }
            }
            """);
    }
}

