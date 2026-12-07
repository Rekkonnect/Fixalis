// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ArgumentPassedAsUnusedParameterAnalyzerTests
    : BaseDiagnosticTests<ArgumentPassedAsUnusedParameterAnalyzer>
{
    [Test]
    public async Task OverrideIgnoringParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Base
            {
                public virtual void Process(int value)
                {
                    Console.WriteLine(value);
                }
            }

            public class Derived : Base
            {
                public override void [|Process|](int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedOverrideIgnoringParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual int Compute(int value) => value;
            }

            public class Derived : Base
            {
                public override int [|Compute|](int value) => 42;
            }
            """);
    }

    [Test]
    public async Task RefParameterOverride_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Update(ref int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void [|Update|](ref int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ParamsParameterOverride_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Add(params int[] values)
                {
                }
            }

            public class Derived : Base
            {
                public override void [|Add|](params int[] values)
                {
                }
            }
            """);
    }

    [Test]
    public async Task MultipleIgnoredParameters_ReportsSingleDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int first, string second)
                {
                }
            }

            public class Derived : Base
            {
                public override void [|Configure|](int first, string second)
                {
                }
            }
            """);
    }

    [Test]
    public async Task OverrideUsingNullConditionalMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int value)
                {
                }
            }

            public class Derived : Base
            {
                private readonly object? _helper = null;

                public override void [|Process|](int value)
                {
                    _helper?.ToString();
                }
            }
            """);
    }

    [Test]
    public async Task OverrideUsingParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Base
            {
                public virtual void Process(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(int value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task NonOverrideUnusedParameter_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process(int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task AbstractOverride_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public abstract class Base
            {
                public abstract void Process(int value);
            }

            public abstract class Derived : Base
            {
                public abstract override void Process(int value);
            }
            """);
    }

    [Test]
    public async Task OutParameterAssigned_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual bool TryGet(out int value)
                {
                    value = 0;
                    return true;
                }
            }

            public class Derived : Base
            {
                public override bool TryGet(out int value)
                {
                    value = 1;
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task PropertyAccessorOverride_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual int Value => 1;
            }

            public class Derived : Base
            {
                public override int Value
                {
                    get
                    {
                        return 2;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task OverrideInNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Outer
            {
                public class Base
                {
                    public virtual void Process(int value)
                    {
                    }
                }

                public class Derived : Base
                {
                    public override void [|Process|](int value)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleOverridesIgnoringParameters_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void First(int value)
                {
                }

                public virtual void Second(string text)
                {
                }
            }

            public class Derived : Base
            {
                public override void [|First|](int value)
                {
                }

                public override void [|Second|](string text)
                {
                }
            }
            """);
    }
}

