// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ArgumentPassedAsUnusedParameterAnalyzerTests
    : BaseDiagnosticTests<ArgumentPassedAsUnusedParameterAnalyzer>
{
    [Test]
    public async Task OverrideIgnoresParameterAndPassesCustomValue_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public enum Permissions
            {
                None,
                Full,
            }

            public class Base
            {
                public virtual void Configure(Permissions permissions)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(Permissions permissions)
                {
                    base.Configure([|Permissions.Full|]);
                }
            }
            """);
    }

    [Test]
    public async Task BaseCallUsesOneParameter_ReportsOnlyTheOther()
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
                public override void Configure(int first, string second)
                {
                    base.Configure(first, [|"value"|]);
                }
            }
            """);
    }

    [Test]
    public async Task NamedBaseArguments_ReportsDiagnostics()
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
                public override void Configure(int first, string second)
                {
                    base.Configure([|second: "value"|], [|first: 1|]);
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedMethodPassesConstantInsteadOfUnusedParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int value) => base.Configure([|1|]);
            }
            """);
    }

    [Test]
    public async Task OverridePassesNullLiteralForUnusedParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(string value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(string value)
                {
                    base.Configure([|null|]);
                }
            }
            """);
    }

    [Test]
    public async Task OverridePassesConstFieldForUnusedParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }
            }

            public class Derived : Base
            {
                private const int DefaultValue = 7;

                public override void Configure(int value)
                {
                    base.Configure([|DefaultValue|]);
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnusedParameters_ReportDiagnostics()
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
                public override void Configure(int first, string second)
                {
                    base.Configure([|1|], [|"value"|]);
                }
            }
            """);
    }

    [Test]
    public async Task OverrideUsesParameterInBaseCall_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public enum Permissions
            {
                None,
                Full,
            }

            public class Base
            {
                public virtual void Configure(Permissions permissions)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(Permissions permissions)
                {
                    base.Configure(permissions);
                }
            }
            """);
    }

    [Test]
    public async Task OverrideUsesParameterElsewhere_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Permissions
            {
                None,
                Full,
            }

            public class Base
            {
                public virtual void Configure(Permissions permissions)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(Permissions permissions)
                {
                    Console.WriteLine(permissions);
                    base.Configure(Permissions.Full);
                }
            }
            """);
    }

    [Test]
    public async Task OverrideIgnoresParameterWithoutCall_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NonOverrideIgnoresParameterAndPassesConstant_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Configure(int value)
                {
                    Apply(1);
                }

                public void Apply(int usedValue)
                {
                    _ = usedValue;
                }
            }
            """);
    }

    [Test]
    public async Task UnrelatedCallWithConstant_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int value)
                {
                    Console.WriteLine(1);
                }
            }
            """);
    }

    [Test]
    public async Task DifferentBaseMethodCallWithConstant_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }

                public void Log(int level)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int value)
                {
                    Log(1);
                }
            }
            """);
    }

    [Test]
    public async Task BaseCallOmitsUnusedParameterArgument_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int first, int second = 0)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int first, int second)
                {
                    base.Configure(first);
                }
            }
            """);
    }

    [Test]
    public async Task OverrideCallsItselfWithConstant_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int value)
                {
                    Configure(1);
                }
            }
            """);
    }

    [Test]
    public async Task PassesNonConstantValue_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int value)
                {
                    var local = 1;
                    base.Configure(local);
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
                public abstract void Configure(int value);
            }

            public abstract class Derived : Base
            {
                public abstract override void Configure(int value);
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
                public override int Value => 2;
            }
            """);
    }
}

