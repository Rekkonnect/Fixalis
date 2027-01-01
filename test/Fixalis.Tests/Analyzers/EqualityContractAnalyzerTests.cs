// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class EqualityContractAnalyzerTests
    : BaseDiagnosticTests<EqualityContractAnalyzer>
{
    [Test]
    public async Task EqualsWithoutGetHashCode_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Value
            {
                public override bool {|FXL0070:Equals|}(object? obj)
                {
                    return obj is Value;
                }
            }
            """);
    }

    [Test]
    public async Task IEquatableWithoutObjectEquals_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class {|FXL0112:Value|} : IEquatable<Value>
            {
                public bool Equals(Value? other)
                {
                    return other is not null;
                }
            }
            """);
    }

    [Test]
    public async Task EqualityOperatorWithoutEquals_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Value
            {
                public static bool operator {|FXL0113:==|}(Value? left, Value? right)
                {
                    return ReferenceEquals(left, right);
                }

                public static bool operator !=(Value? left, Value? right)
                {
                    return !ReferenceEquals(left, right);
                }
            }
            """);
    }

    [Test]
    public async Task CompleteContract_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Value : IEquatable<Value>
            {
                public override bool Equals(object? obj)
                {
                    return obj is Value other && Equals(other);
                }

                public bool Equals(Value? other)
                {
                    return other is not null;
                }

                public override int GetHashCode()
                {
                    return 0;
                }

                public static bool operator ==(Value? left, Value? right)
                {
                    return ReferenceEquals(left, right)
                        || left is not null && left.Equals(right);
                }

                public static bool operator !=(Value? left, Value? right)
                {
                    return !(left == right);
                }
            }
            """);
    }

    [Test]
    public async Task Record_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record Person(string Name);
            """);
    }

    [Test]
    public async Task RecordStruct_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public record struct Point(int X, int Y);
            """);
    }

    [Test]
    public async Task StructWithIEquatable_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Value : IEquatable<Value>
            {
                public bool Equals(Value other)
                {
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task UnrelatedType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Value
            {
                public int Number { get; set; }
            }
            """);
    }

    [Test]
    public async Task OperatorWithPlainEquals_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Value
            {
                public bool Equals(Value? other)
                {
                    return other is not null;
                }

                public static bool operator ==(Value? left, Value? right)
                {
                    return ReferenceEquals(left, right);
                }

                public static bool operator !=(Value? left, Value? right)
                {
                    return !ReferenceEquals(left, right);
                }
            }
            """);
    }

    [Test]
    public async Task NestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public override bool {|FXL0070:Equals|}(object? obj)
                    {
                        return obj is Inner;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleTypes_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class First
            {
                public override bool {|FXL0070:Equals|}(object? obj)
                {
                    return obj is First;
                }
            }

            public class Second
            {
                public static bool operator {|FXL0113:==|}(Second? left, Second? right)
                {
                    return ReferenceEquals(left, right);
                }

                public static bool operator !=(Second? left, Second? right)
                {
                    return !ReferenceEquals(left, right);
                }
            }
            """);
    }

    [Test]
    public async Task EqualsWithoutGetHashCode_ReportsFXL0070()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0070", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Value
            {
                public override bool {|#0:Equals|}(object? obj)
                {
                    return obj is Value;
                }
            }
            """);
    }

    [Test]
    public async Task IEquatableWithoutObjectEquals_ReportsFXL0112()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0112", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class {|#0:Value|} : IEquatable<Value>
            {
                public bool Equals(Value? other)
                {
                    return other is not null;
                }
            }
            """);
    }

    [Test]
    public async Task EqualityOperatorWithoutEquals_ReportsFXL0113()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0113", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Value
            {
                public static bool operator {|#0:==|}(Value? left, Value? right)
                {
                    return ReferenceEquals(left, right);
                }

                public static bool operator !=(Value? left, Value? right)
                {
                    return !ReferenceEquals(left, right);
                }
            }
            """);
    }
}

