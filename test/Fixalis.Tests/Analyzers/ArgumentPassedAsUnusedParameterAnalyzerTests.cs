// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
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
    public async Task OverrideIgnoresParameterWithoutBaseCall_NoDiagnostics()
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
    public async Task MultipleUnusedParameters_ReportsDiagnostics()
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
    public async Task NonBaseInvocationWithUnusedParameter_NoDiagnostics()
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
                    Console.WriteLine("ignored");
                }
            }
            """);
    }

    [Test]
    public async Task BaseCallToDifferentMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int value)
                {
                }

                public override string ToString() => "base";
            }

            public class Derived : Base
            {
                public override void Configure(int value)
                {
                    _ = base.ToString();
                }
            }
            """);
    }

    [Test]
    public async Task BaseOverloadWithoutArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Base
            {
                public virtual void Configure(int first, string second)
                {
                }

                public void Configure(int first)
                {
                }
            }

            public class Derived : Base
            {
                public override void Configure(int first, string second)
                {
                    base.Configure(first);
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
                public void Configure(int value)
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

