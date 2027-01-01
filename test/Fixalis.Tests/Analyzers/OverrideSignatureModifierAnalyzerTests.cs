// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class OverrideSignatureModifierAnalyzerTests
    : BaseDiagnosticTests<OverrideSignatureModifierAnalyzer>
{
    [Test]
    public async Task DefaultValueChanged_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int value = 1)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(int [|value|] = 2)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ParamsAdded_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int[] values)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(params int[] [|values|])
                {
                }
            }
            """);
    }

    [Test]
    public async Task ParamsRemoved_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(params int[] values)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(int[] [|values|])
                {
                }
            }
            """);
    }

    [Test]
    public async Task DefaultValueDropped_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int value = 1)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(int [|value|])
                {
                }
            }
            """);
    }

    [Test]
    public async Task ExactMatch_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int value = 1)
                {
                }

                public virtual void Collect(params string[] values)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(int value = 1)
                {
                }

                public override void Collect(params string[] values)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NonOverride_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int value = 1)
                {
                }
            }

            public class Derived : Base
            {
                public new void Process(int value = 2)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceImplementation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public interface IProcessor
            {
                void Process(int value = 1);
            }

            public class Processor : IProcessor
            {
                public void Process(int value = 2)
                {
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

            public class Base
            {
                public virtual void Process(int value = 1)
                {
                }
            }

            public class Container
            {
                public class Derived : Base
                {
                    public override void Process(int [|value|] = 3)
                    {
                    }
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
                public virtual int Value => 0;
            }

            public class Derived : Base
            {
                public override int Value => 1;
            }
            """);
    }

    [Test]
    public async Task MultipleChangedOverrides_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int value = 1)
                {
                }

                public virtual void Collect(params int[] values)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(int [|value|] = 2)
                {
                }

                public override void Collect(int[] [|values|])
                {
                }
            }
            """);
    }

    [Test]
    public async Task SecondParameterDrifted_ReportsOnDriftingParameter()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Process(int first, int second = 1)
                {
                }
            }

            public class Derived : Base
            {
                public override void Process(int first, int [|second|] = 2)
                {
                }
            }
            """);
    }
}

