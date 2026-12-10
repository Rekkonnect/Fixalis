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
                    public int Value;

                    public void Touch()
                    {
                        Value++;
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
                    Value++;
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

    [Test]
    public async Task MutationFollowedByRead_NoDiagnostics()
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
                    counter.Increment();
                    Console.WriteLine(counter.Value);
                }
            }
            """);
    }

    [Test]
    public async Task MutationFollowedByPassingByValue_NoDiagnostics()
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
                public void Mutate(Counter counter)
                {
                    counter.Increment();
                    Use(counter);
                }

                private static void Use(Counter counter)
                {
                }
            }
            """);
    }

    [Test]
    public async Task MutationFollowedByReturn_NoDiagnostics()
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
                public Counter Mutate(Counter counter)
                {
                    counter.Increment();
                    return counter;
                }
            }
            """);
    }

    [Test]
    public async Task MutationFollowedByRefArgument_NoDiagnostics()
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
                public void Mutate(Counter counter)
                {
                    counter.Increment();
                    Use(ref counter);
                }

                private static void Use(ref Counter counter)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ConsecutiveMutations_ReportLastMutation()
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

                public void Set(int value)
                {
                }
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    counter.Increment();
                    [|counter.Set(0)|];
                }
            }
            """);
    }

    [Test]
    public async Task ReadBetweenMutations_ReportLastMutation()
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

                public void Set(int value)
                {
                    Value = value;
                }
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    counter.Increment();
                    Console.WriteLine(counter.Value);
                    [|counter.Set(0)|];
                }
            }
            """);
    }

    [Test]
    public async Task FrameworkStructMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public string Format(DateTime value)
                {
                    return value.ToString();
                }
            }
            """);
    }

    [Test]
    public async Task ReadonlyStructMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public readonly struct Counter
            {
                public void Increment()
                {
                }
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    counter.Increment();
                }
            }
            """);
    }

    [Test]
    public async Task ReadonlyMember_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public readonly void Read()
                {
                }
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    counter.Read();
                }
            }
            """);
    }

    [Test]
    public async Task ConditionalMutation_NoDiagnostics()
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
                public void Mutate(Counter counter, bool condition)
                {
                    if (condition)
                    {
                        counter.Increment();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MutationInLoop_NoDiagnostics()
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
                public void Mutate(Counter counter, bool condition)
                {
                    while (condition)
                    {
                        counter.Increment();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MutationInNestedFunction_NoDiagnostics()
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
                public void Mutate(Counter counter)
                {
                    Update();
                    Console.WriteLine(counter);

                    void Update()
                    {
                        counter.Increment();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ObjectOverrideAfterMutation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;

                public void Increment()
                {
                    Value++;
                }

                public override string ToString()
                {
                    return Value.ToString();
                }
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    counter.Increment();
                    Console.WriteLine(counter.ToString());
                }
            }
            """);
    }

    [Test]
    public async Task NestedStructFieldMutation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Inner
            {
                public void Touch()
                {
                }
            }

            public struct Outer
            {
                public Inner Inner;
            }

            public class Program
            {
                public void Mutate(Outer outer)
                {
                    [|outer.Inner.Touch()|];
                }
            }
            """);
    }

    [Test]
    public async Task ConstructorParameterMutation_ReportsDiagnostic()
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
                public Program(Counter counter)
                {
                    [|counter.Increment()|];
                }
            }
            """);
    }

    [Test]
    public async Task LocalFunctionParameterMutation_ReportsDiagnostic()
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
                public void Mutate()
                {
                    Update(default);

                    void Update(Counter counter)
                    {
                        [|counter.Increment()|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task AbstractMethod_NoDiagnostics()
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

            public abstract class Program
            {
                public abstract void Mutate(Counter counter);
            }
            """);
    }

    [Test]
    public async Task PartialMethodDeclaration_NoDiagnostics()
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

            public partial class Program
            {
                partial void Mutate(Counter counter);
            }
            """);
    }

    [Test]
    public async Task CompoundAssignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    [|counter.Value|] += 1;
                }
            }
            """);
    }

    [Test]
    public async Task CoalesceAssignment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int? Value;
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    [|counter.Value|] ??= 1;
                }
            }
            """);
    }

    [Test]
    public async Task Increment_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    [|counter.Value|]++;
                }
            }
            """);
    }

    [Test]
    public async Task RefExtensionMutation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public static class Extensions
            {
                public static void Mutate(this ref Counter counter)
                {
                    counter.Value++;
                }
            }

            public class Program
            {
                public void Run(Counter counter)
                {
                    [|counter.Mutate()|];
                }
            }
            """);
    }

    [Test]
    public async Task LocalAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    var copy = counter;
                    copy.Value = 1;
                }
            }
            """);
    }

    [Test]
    public async Task WholeParameterAssignment_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    counter = new Counter();
                }
            }
            """);
    }

    [Test]
    public async Task NameofOnly_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    Console.WriteLine(nameof(counter));
                }
            }
            """);
    }

    [Test]
    public async Task MutationInLogicalExpression_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public class Program
            {
                public void Mutate(Counter counter, bool condition)
                {
                    var result = condition && (counter.Value = 1) == 1;
                    Console.WriteLine(result);
                }
            }
            """);
    }

    [Test]
    public async Task ParenthesizedReceiver_ReportsDiagnostic()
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
                public void Mutate(Counter counter)
                {
                    [|(counter).Increment()|];
                }
            }
            """);
    }

    [Test]
    public async Task InheritedObjectMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public struct Counter
            {
                public int Value;
            }

            public class Program
            {
                public void Mutate(Counter counter)
                {
                    Console.WriteLine(counter.ToString());
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IMutator
            {
                void Mutate();
            }

            public struct Counter : IMutator
            {
                public void Mutate()
                {
                }
            }

            public class Program
            {
                public void Run(Counter counter)
                {
                    ((IMutator)counter).Mutate();
                }
            }
            """);
    }
}

