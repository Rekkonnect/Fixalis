// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class CanonicalBclConstantCodeFixTests
    : BaseCodeFixTests<CanonicalBclConstantAnalyzer, CanonicalBclConstantCodeFix>
{
    [Test]
    public async Task ZeroGuid_ReplacesWithGuidEmpty()
    {
        Test.CodeActionEquivalenceKey = CanonicalBclConstantCodeFix.GuidEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid Process()
                {
                    return new {|FXL0061:Guid|}();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid Process()
                {
                    return Guid.Empty;
                }
            }
            """);
    }

    [Test]
    public async Task TargetTypedZeroGuid_ReplacesWithGuidEmpty()
    {
        Test.CompilerDiagnostics = Microsoft.CodeAnalysis.Testing.CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = CanonicalBclConstantCodeFix.GuidEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Guid value = {|FXL0061:new()|};
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    Guid value = Guid.Empty;
                }
            }
            """);
    }

    [Test]
    public async Task ZeroTimeSpan_ReplacesWithTimeSpanZero()
    {
        Test.CodeActionEquivalenceKey = CanonicalBclConstantCodeFix.TimeSpanEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Process()
                {
                    return TimeSpan.FromSeconds({|FXL0116:0|});
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Process()
                {
                    return TimeSpan.Zero;
                }
            }
            """);
    }

    [Test]
    public async Task UnixEpochDateTime_ReplacesWithDateTimeUnixEpoch()
    {
        Test.CodeActionEquivalenceKey = CanonicalBclConstantCodeFix.DateTimeEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Process()
                {
                    return new {|FXL0117:DateTime|}(1970, 1, 1);
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Process()
                {
                    return DateTime.UnixEpoch;
                }
            }
            """);
    }

    [Test]
    public async Task EmptyArray_ReplacesWithArrayEmpty()
    {
        Test.CodeActionEquivalenceKey = CanonicalBclConstantCodeFix.ArrayEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int[] Process()
                {
                    return new {|FXL0118:int|}[0];
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public int[] Process()
                {
                    return Array.Empty<int>();
                }
            }
            """);
    }

    [Test]
    public async Task BatchCanonicalConstants_ReplacesAll()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = CanonicalBclConstantCodeFix.GuidEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid First() => new {|FXL0061:Guid|}();

                public Guid Second() => new {|FXL0061:Guid|}();
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public Guid First() => Guid.Empty;

                public Guid Second() => Guid.Empty;
            }
            """);
    }

    [Test]
    public async Task NonZeroValues_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public TimeSpan Process()
                {
                    return TimeSpan.FromSeconds(1);
                }
            }
            """);
    }
    [Test]
    public async Task TargetTypedUnixEpochDateTime_ReplacesWithDateTimeUnixEpoch()
    {
        Test.CompilerDiagnostics = Microsoft.CodeAnalysis.Testing.CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = CanonicalBclConstantCodeFix.DateTimeEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    DateTime value = {|FXL0117:new(1970, 1, 1)|};
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    DateTime value = DateTime.UnixEpoch;
                }
            }
            """);
    }
}

