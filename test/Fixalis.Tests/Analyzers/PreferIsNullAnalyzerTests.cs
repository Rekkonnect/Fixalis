// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class PreferIsNullAnalyzerTests
    : BaseDiagnosticTests<PreferIsNullAnalyzer>
{
    private const string PlainMessage =
        "Prefer 'is null' over '== null' for clarity and to avoid operator overload issues";

    private const string OverloadedMessage = PlainMessage
        + "; this operator is overloaded, so 'is null' checks for null directly instead of calling the overload";

    private void ExpectDiagnostic(string message)
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0019", DiagnosticSeverity.Info)
                .WithLocation(0)
                .WithMessage(message));
    }

    [Test]
    public async Task EqualityWithNull_ReportsDiagnostic()
    {
        ExpectDiagnostic(PlainMessage);

        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string? value)
                {
                    if ({|#0:value == null|})
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task InequalityWithNull_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string? value)
                {
                    if ([|value != null|])
                    {
                        Console.WriteLine("not null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullOnLeft_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string? value)
                {
                    if ([|null == value|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task IsNull_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string? value)
                {
                    if (value is null)
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task IsNotNull_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string? value)
                {
                    if (value is not null)
                    {
                        Console.WriteLine("not null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ValueType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(int value)
                {
                    if (value == 0)
                    {
                        Console.WriteLine("zero");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ReferenceType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(Program? p)
                {
                    if ([|p == null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NonNullComparison_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string? a, string? b)
                {
                    if (a == b)
                    {
                        Console.WriteLine("equal");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableValueType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;

            namespace Example;

            public class Program
            {
                public void Check(int? value)
                {
                    if (value == null)
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task OverloadedEquality_ReportsDiagnostic()
    {
        ExpectDiagnostic(OverloadedMessage);

        await TestCodeAsync(
            """
            #nullable enable
            using System;

            namespace Example;

            public class Marker
            {
                public static bool operator ==(Marker? left, Marker? right)
                {
                    return ReferenceEquals(left, right);
                }

                public static bool operator !=(Marker? left, Marker? right)
                {
                    return !(left == right);
                }

                public override bool Equals(object? obj)
                {
                    return ReferenceEquals(this, obj);
                }

                public override int GetHashCode()
                {
                    return 0;
                }
            }

            public class Program
            {
                public void Check(Marker? value)
                {
                    if ({|#0:value == null|})
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GenericTypeParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check<T>(T value)
                    where T : class
                {
                    if ([|value == null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullEqualsNull_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check()
                {
                    if (null == null)
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task RelationalOperator_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(int left, int right)
                {
                    if (left > right)
                    {
                        Console.WriteLine("greater");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task InLambda_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check()
                {
                    Action<string?> action = value =>
                    {
                        if ([|value == null|])
                        {
                            Console.WriteLine("null");
                        }
                    };
                    action(null);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleComparisons_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(string? first, string? second)
                {
                    if ([|first == null|])
                    {
                        Console.WriteLine("first");
                    }

                    if ([|second != null|])
                    {
                        Console.WriteLine("second");
                    }
                }
            }
            """);
    }
}

