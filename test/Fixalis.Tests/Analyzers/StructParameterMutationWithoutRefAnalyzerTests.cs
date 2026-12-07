// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class StructParameterMutationWithoutRefAnalyzerTests
    : BaseDiagnosticTests<StructParameterMutationWithoutRefAnalyzer>
{
    [Test]
    public async Task StructParameterInvocation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value { get; set; }

                public void Increment()
                {
                    Value++;
                }
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    [|counter.Increment()|];
                }
            }
            """);
    }

    [Test]
    public async Task StructParameterPropertySetter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value { get; set; }
            }

            public class Program
            {
                public void Set(Counter counter)
                {
                    [|counter.Value|] = 10;
                }
            }
            """);
    }

    [Test]
    public async Task RefParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public void Increment()
                {
                }
            }

            public class Program
            {
                public void Mutate(ref Counter counter)
                {
                    counter.Increment();
                }
            }
            """);
    }

    [Test]
    public async Task OutParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public void Increment()
                {
                }
            }

            public class Program
            {
                public void Mutate(out Counter counter)
                {
                    counter = default;
                    counter.Increment();
                }
            }
            """);
    }

    [Test]
    public async Task InParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public void Increment()
                {
                }
            }

            public class Program
            {
                public void Mutate(in Counter counter)
                {
                    counter.Increment();
                }
            }
            """);
    }

    [Test]
    public async Task ClassParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Mutator
            {
                public void Increment()
                {
                }
            }

            public class Program
            {
                public void Mutate(Mutator mutator)
                {
                    mutator.Increment();
                }
            }
            """);
    }

    [Test]
    public async Task ReadOnlyProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public Counter(int value)
                {
                    Value = value;
                }

                public int Value { get; }
            }

            public class Program
            {
                public int Read(Counter counter)
                {
                    return counter.Value;
                }
            }
            """);
    }

    [Test]
    public async Task LocalOrFieldInvocation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public void Increment()
                {
                }
            }

            public class Program
            {
                private readonly Counter _counter;

                public void Mutate()
                {
                    var counter = new Counter();
                    counter.Increment();
                    _counter.Increment();
                }
            }
            """);
    }

    [Test]
    public async Task StaticInvocation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public static void Reset()
                {
                }
            }

            public class Program
            {
                public void Mutate()
                {
                    Counter.Reset();
                }
            }
            """);
    }

    [Test]
    public async Task ValueTypeNonStructParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public string Format(Color color)
                {
                    return color.ToString();
                }
            }
            """);
    }

    [Test]
    public async Task StaticProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public DateTime Now()
                {
                    return DateTime.Now;
                }
            }
            """);
    }

    [Test]
    public async Task ClassParameterPropertySetter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Counter
            {
                public int Value { get; set; }
            }

            public class Program
            {
                public void Set(Counter counter)
                {
                    counter.Value = 10;
                }
            }
            """);
    }

    [Test]
    public async Task LocalPropertySetter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value { get; set; }
            }

            public class Program
            {
                public void Set()
                {
                    var counter = new Counter();
                    counter.Value = 10;
                }
            }
            """);
    }

    [Test]
    public async Task RefParameterPropertySetter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value { get; set; }
            }

            public class Program
            {
                public void Set(ref Counter counter)
                {
                    counter.Value = 10;
                }
            }
            """);
    }

    [Test]
    public async Task NestedTypeParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Outer
            {
                public struct Inner
                {
                    public void Touch()
                    {
                    }
                }

                public void Mutate(Inner inner)
                {
                    [|inner.Touch()|];
                }
            }
            """);
    }

    [Test]
    public async Task MultipleMutatedParameters_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value { get; set; }

                public void Increment()
                {
                }
            }

            public class Program
            {
                public void Mutate(Counter first, Counter second)
                {
                    [|first.Increment()|];
                    [|second.Value|] = 10;
                }
            }
            """);
    }
}

