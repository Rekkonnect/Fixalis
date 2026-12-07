// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Core;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
[DependsOn<InstanceReferenceHelpersTests>]
public sealed class MemberCanBeConvertedToStaticAnalyzerTests
    : BaseDiagnosticTests<MemberCanBeConvertedToStaticAnalyzer>
{
    [Test]
    public async Task SimpleNonStatic()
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
                public void [|CanBeStatic|]()
                {
                    int x = 4;
                    Console.WriteLine(x);
                }
            }
            """);
    }

    [Test]
    public async Task NoDiagnosticsOnInstanceStateMembers()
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
                public int X => 1;
                public int _x = 1;
                public readonly int _x2 = 1;
                public event Action? X1 = null;
                public event Action? X2 { add {} remove {} }

                public int this[int index] => 1;
            }
            """);
    }

    [Test]
    public async Task NoDiagnosticsOnNonStaticClassesWithOnlyStaticMembers()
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
                public static void Nothing() { }
            }
            """);
    }

    [Test]
    public async Task NoDiagnosticsOnNonStaticInterfaceMember()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public interface ISomething
            {
                public void Nothing();
            }
            """);
    }

    [Test]
    public async Task NoDiagnosticsOnIrrelevantTypeKinds()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public interface ISomething;
            public enum E;
            public delegate void D(int x);
            """);
    }

    [Test]
    public async Task ExpressionBodiedMethod_ReportsDiagnostic()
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
                public int [|GetValue|]() => 42;
            }
            """);
    }

    [Test]
    public async Task MethodReferencingInstanceField_NoDiagnostics()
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
                private int _value;

                public int GetValue() => _value;
            }
            """);
    }

    [Test]
    public async Task VirtualAndOverrideMethods_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Base
            {
                public virtual void Run()
                {
                }
            }

            public class Derived : Base
            {
                public override void Run()
                {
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
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public abstract class Base
            {
                public abstract void Run();
            }
            """);
    }

    [Test]
    public async Task StructMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public struct Point
            {
                public int [|GetX|]() => 42;
            }
            """);
    }

    [Test]
    public async Task MethodInNestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public int [|GetValue|]() => 42;
                }
            }
            """);
    }

    [Test]
    public async Task MultipleConvertibleMethods_ReportsDiagnostics()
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
                public int [|GetValue|]() => 42;

                public string [|GetName|]() => "value";
            }
            """);
    }
}

