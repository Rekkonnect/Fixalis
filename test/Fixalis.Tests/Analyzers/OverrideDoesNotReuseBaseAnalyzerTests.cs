// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;
using Garyon.Objects;
using Microsoft.CodeAnalysis;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class OverrideDoesNotReuseBaseAnalyzerTests
    : BaseDiagnosticTests<OverrideDoesNotReuseBaseAnalyzer>
{
    [Test]
    public async Task DescriptorIsHiddenByDefault()
    {
        var descriptor = Singleton<FxlDiagnosticDescriptorStorage>.Instance[0080]!;
        await Assert.That(descriptor.DefaultSeverity).IsEqualTo(DiagnosticSeverity.Hidden);
    }

    [Test]
    public async Task OverrideWithoutBaseCall_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    Console.WriteLine(doubled + tripled);
                }
            }

            public class DerivedService : BaseService
            {
                public override void [|Process|](int value)
                {
                    int halved = value / 2;
                    Console.WriteLine(halved);
                }
            }
            """);
    }

    [Test]
    public async Task OverrideWithBaseCall_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Process(int value)
                {
                    int doubled = value * 2;
                    int tripled = value * 3;
                    Console.WriteLine(doubled + tripled);
                }
            }

            public class DerivedService : BaseService
            {
                public override void Process(int value)
                {
                    base.Process(value);
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task PropertyOverrideWithoutBaseAccess_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                private int _value;

                public virtual int Value
                {
                    get
                    {
                        _value = _value == 0 ? 1 : _value;
                        return _value;
                    }
                    set
                    {
                        _value = value;
                        Console.WriteLine(value);
                    }
                }
            }

            public class DerivedService : BaseService
            {
                public override int [|Value|]
                {
                    get { return 42; }
                    set { Console.WriteLine(value); }
                }
            }
            """);
    }

    [Test]
    public async Task AbstractBase_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public abstract class BaseService
            {
                public abstract void Process(int value);
            }

            public class DerivedService : BaseService
            {
                public override void Process(int value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task TrivialBaseBody_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void Empty()
                {
                }

                public virtual void Throwing()
                {
                    throw new InvalidOperationException();
                }

                public virtual int Simple()
                {
                    return 1;
                }
            }

            public class DerivedService : BaseService
            {
                public override void Empty()
                {
                    Console.WriteLine(1);
                }

                public override void Throwing()
                {
                    Console.WriteLine(2);
                }

                public override int Simple()
                {
                    return 2;
                }
            }
            """);
    }

    [Test]
    public async Task ObjectOverridesAndHooks_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public override string ToString()
                {
                    string value = "base";
                    return value;
                }

                protected virtual void OnChanged(int value)
                {
                    Console.WriteLine(value);
                    Console.WriteLine(value + 1);
                }
            }

            public class DerivedService : BaseService
            {
                public override string ToString() => "derived";

                protected override void OnChanged(int value)
                {
                    Console.WriteLine(value);
                }
            }
            """);
    }

    [Test]
    public async Task IndexerWithBaseAccess_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual int this[int index]
                {
                    get
                    {
                        Console.WriteLine(index);
                        return index;
                    }
                }
            }

            public class DerivedService : BaseService
            {
                public override int this[int index]
                {
                    get
                    {
                        Console.WriteLine(index);
                        return base[index];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NestedOverride_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Container
            {
                public class BaseService
                {
                    public virtual void Process()
                    {
                        Console.WriteLine(1);
                        Console.WriteLine(2);
                    }
                }

                public class DerivedService : BaseService
                {
                    public override void [|Process|]()
                    {
                        Console.WriteLine(3);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoOverridesWithoutBaseCall_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class BaseService
            {
                public virtual void First()
                {
                    Console.WriteLine(1);
                    Console.WriteLine(2);
                }

                public virtual int Second()
                {
                    int value = 1;
                    return value + 1;
                }
            }

            public class DerivedService : BaseService
            {
                public override void [|First|]()
                {
                    Console.WriteLine(3);
                }

                public override int [|Second|]()
                {
                    return 4;
                }
            }
            """);
    }

    [Test]
    public async Task GeneratedOverride_NoDiagnostics()
    {
        await TestCodeAsync(
            [
                new TestSourceFile(
                    "BaseService.cs",
                    """
                    using System;

                    namespace Example;

                    public class BaseService
                    {
                        public virtual void Process(int value)
                        {
                            int doubled = value * 2;
                            int tripled = value * 3;
                            Console.WriteLine(doubled + tripled);
                        }
                    }
                    """),
                new TestSourceFile(
                    "Generated.g.cs",
                    """
                    // <auto-generated/>
                    using System;

                    namespace Example;

                    public partial class DerivedService : BaseService
                    {
                        public override void Process(int value)
                        {
                            Console.WriteLine(value);
                        }
                    }
                    """),
                new TestSourceFile(
                    "GeneratedPartial.cs",
                    """
                    namespace Example;

                    public partial class DerivedService;
                    """),
            ]);
    }
}

