// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnsafeSizeOfOnReferenceTypeAnalyzerTests
    : BaseDiagnosticTests<UnsafeSizeOfOnReferenceTypeAnalyzer>
{
    [Test]
    public async Task UnsafeSizeOfString_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|];
                }
            }
            """);
    }

    [Test]
    public async Task UnsafeSizeOfObject_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<object>()|];
                }
            }
            """);
    }

    [Test]
    public async Task UnsafeSizeOfInt_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Unsafe.SizeOf<int>();
                }
            }
            """);
    }

    [Test]
    public async Task UnsafeSizeOfStruct_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public struct Point
            {
                public int X;
                public int Y;
            }

            public class Program
            {
                public int GetSize()
                {
                    return Unsafe.SizeOf<Point>();
                }
            }
            """);
    }

    [Test]
    public async Task MarshalSizeOfString_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Marshal.SizeOf<string>();
                }
            }
            """);
    }

    [Test]
    public async Task NonGenericSizeOfOverloads_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    int sizeOfPrimitive = sizeof(int);
                    int sizeOfString = Marshal.SizeOf(typeof(string));
                    return sizeOfPrimitive + sizeOfString;
                }
            }
            """);
    }

    [Test]
    public async Task ForeignUnsafeType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example.Helpers
            {
                public static class Unsafe
                {
                    public static int SizeOf<T>()
                    {
                        return 0;
                    }
                }
            }

            namespace Example
            {
                public class Program
                {
                    public int GetSize()
                    {
                        return Helpers.Unsafe.SizeOf<string>();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task LocalNonGenericUnsafeSizeOf_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace System.Runtime.CompilerServices
            {
                public static class Unsafe
                {
                    public static int SizeOf(Type type)
                    {
                        return 0;
                    }
                }
            }

            namespace Example
            {
                public class Program
                {
                    public int GetSize()
                    {
                        return Unsafe.SizeOf(typeof(string));
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ClassConstrainedTypeArgument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize<T>()
                    where T : class
                {
                    return [|Unsafe.SizeOf<T>()|];
                }
            }
            """);
    }

    [Test]
    public async Task StructConstrainedTypeArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize<T>()
                    where T : struct
                {
                    return Unsafe.SizeOf<T>();
                }
            }
            """);
    }

    [Test]
    public async Task NestedTypeInvocation_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public int GetSize()
                    {
                        return [|Unsafe.SizeOf<string>()|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnsafeSizeOfCalls_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|] + [|Unsafe.SizeOf<object>()|];
                }
            }
            """);
    }
}

