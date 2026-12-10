// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RedundantNullCheckAnalyzerTests
    : BaseDiagnosticTests<RedundantNullCheckAnalyzer>
{
    [Test]
    public async Task NonNullableReference_EqualityCheck_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string value)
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
    public async Task NonNullableReference_InequalityCheck_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string value)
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
    public async Task NullableReference_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable enable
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
                    if (value == null)
                    {
                        Console.WriteLine("null");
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
            #nullable enable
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
    public async Task ConstantPattern_NonNullableReference_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if ([|value is null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConstantPattern_NullableReference_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable enable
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
    public async Task NullOnLeftSide_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check(string value)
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
    public async Task LocalVariable_NonNullableReference_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Check()
                {
                    string value = "test";
                    if ([|value == null|])
                    {
                        Console.WriteLine("null");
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
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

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
    public async Task InvocationResult_EqualityCheck_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;

            namespace Example;

            public class Program
            {
                public void Check()
                {
                    if (GetValue() == null)
                    {
                        Console.WriteLine("null");
                    }
                }

                private string GetValue() => "value";
            }
            """);
    }

    [Test]
    public async Task Field_NonNullableReference_EqualityCheck_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;

            namespace Example;

            public class Program
            {
                private string _value = "value";

                public void Check()
                {
                    if ([|_value == null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task Property_NonNullableReference_EqualityCheck_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;

            namespace Example;

            public class Program
            {
                public string Value { get; } = "value";

                public void Check()
                {
                    if ([|Value == null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task SwitchCaseNull_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;

            namespace Example;

            public class Program
            {
                public void Check(string? value)
                {
                    switch (value)
                    {
                        case null:
                            Console.WriteLine("null");
                            break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableDisabledParameter_Pattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable disable
            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if ([|value is null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableDisabledLocal_Pattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable disable
            using System;

            namespace Example;

            public class Program
            {
                public void Check()
                {
                    string value = "value";
                    if ([|value is null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableDisabledField_Pattern_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable disable
            using System;

            namespace Example;

            public class Program
            {
                private string _value = "value";

                public void Check()
                {
                    if ([|_value is null|])
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableDisabledProperty_Pattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable disable
            using System;

            namespace Example;

            public class Program
            {
                public string Value { get; } = "value";

                public void Check()
                {
                    if (Value is null)
                    {
                        Console.WriteLine("null");
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableDisabledInvocation_Pattern_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable disable
            using System;

            namespace Example;

            public class Program
            {
                public void Check()
                {
                    if (GetValue() is null)
                    {
                        Console.WriteLine("null");
                    }
                }

                private string GetValue() => "value";
            }
            """);
    }

    [Test]
    public async Task NullableValueType_Pattern_NoDiagnostics()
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
                    if (value is null)
                    {
                        Console.WriteLine("null");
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
            #nullable enable
            using System;

            namespace Example;

            public class Program
            {
                public void Check()
                {
                    Action<string> action = value =>
                    {
                        if ([|value == null|])
                        {
                            Console.WriteLine("null");
                        }
                    };
                    action("value");
                }
            }
            """);
    }

    [Test]
    public async Task OverloadedEquality_NoDiagnostics()
    {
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
                public void Check(Marker value)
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
    public async Task MultipleNullChecks_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            #nullable enable
            using System;

            namespace Example;

            public class Program
            {
                public void Check(string first, string second)
                {
                    if ([|first == null|])
                    {
                        Console.WriteLine("first");
                    }

                    if ([|second is null|])
                    {
                        Console.WriteLine("second");
                    }
                }
            }
            """);
    }
}

