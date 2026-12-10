// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ClassCanBeConvertedToStaticAnalyzerTests
    : BaseDiagnosticTests<ClassCanBeConvertedToStaticAnalyzer>
{
    [Test]
    public async Task DiagnosticOnNonStaticClassWithOnlyStaticMembers()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class [|Program|]
            {
                public static void Nothing() { }
            }
            """);
    }

    [Test]
    public async Task DiagnosticOnNonStaticClassWithExplicitParameterlessCtor()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class [|Program|]
            {
                public Program() { }
            }
            """);
    }

    [Test]
    public async Task NoDiagnosticOnNonStaticClassesWithAnyBaseType()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Inheriting1 : AClass;
            public class Inheriting2 : I1;
            public class Inheriting3 : AClass, I1;
            public class Inheriting4 : AClass, I1, I2;

            public partial class Partial1;
            public partial class Partial1 : I1;
            
            public partial class Partial2 : AClass;
            public partial class Partial2 : I1;

            public partial class Partial3;
            public partial class Partial3 : AClass;
            
            public interface I1;
            public interface I2;
            public abstract class AClass;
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
    public async Task StaticClass_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public static class Program
            {
                public static void Nothing() { }
            }
            """);
    }

    [Test]
    public async Task ClassWithOnlyStaticField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class [|Program|]
            {
                public static int Value = 1;
            }
            """);
    }

    [Test]
    public async Task ClassWithNestedClass_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class [|Outer|]
            {
                public class [|Inner|]
                {
                    public static void Nothing() { }
                }
            }
            """);
    }

    [Test]
    public async Task ClassWithNestedInstanceType_ReportsOnlyOuter()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class [|Outer|]
            {
                public class Inner
                {
                    public int Value = 1;
                }
            }
            """);
    }

    [Test]
    public async Task AbstractClass_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public abstract class Program
            {
            }
            """);
    }

    [Test]
    public async Task NonClassTypeKinds_NoDiagnostics()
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
                public static void Nothing() { }
            }

            public interface ISomething
            {
            }

            public enum E
            {
            }

            public delegate void D();
            """);
    }

    [Test]
    public async Task MultipleConvertibleClasses_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class [|First|]
            {
                public static int Value = 1;
            }

            public class [|Second|]
            {
                public static void Nothing() { }
            }
            """);
    }
}

