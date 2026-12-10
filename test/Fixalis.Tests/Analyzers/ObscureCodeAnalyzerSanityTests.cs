// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Tests.Analyzers;

public sealed class ObscureSyntaxAnalyzerSanityTests : BaseAnalyzerSanityTests
{
    [Test]
    public async Task Arglist(CancellationToken cancellationToken)
    {
        await TestSingleCSharpSourceFixalis(
            """
            using System;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public static void Main(string[] args)
                {
                    const string greetings = "Hello World!";
                    Console.WriteLine(greetings);

                    var list = greetings.ToList();
                    var onThis = greetings.ToString();
                    Something(__arglist());
                }

                public static void Something(__arglist)
                {
                }
            }
            """,
            cancellationToken);
    }

    [Test]
    public async Task MakeRefAndAlike(CancellationToken cancellationToken)
    {
        await TestSingleCSharpSourceFixalis(
            """
            using System;

            namespace Example;

            public class Program
            {
                public static void Main(string[] args)
                {
                    int x = 3;
                    var xRef = __makeref(x);
                    Console.WriteLine(__reftype(xRef));
                    Console.WriteLine(__refvalue(xRef, int));

                    __refvalue(xRef, int) = 10;
                    Console.WriteLine(__refvalue(xRef, int));
                }
            }
            """,
            cancellationToken);
    }

    [Test]
    public async Task MakeRefForSizeOf(CancellationToken cancellationToken)
    {
        await TestSingleCSharpSourceFixalis(
            """
            using System;

            namespace Example;

            public class Program
            {
                public static int SizeOf<T>()
                    where T : struct
                {
                    T[] tArray = new T[2];

                    var tRef0 = __makeref(tArray[0]);
                    var tRef1 = __makeref(tArray[1]);

                    IntPtr ptrToT0 = *((IntPtr*)&tRef0);
                    IntPtr ptrToT1 = *((IntPtr*)&tRef1);

                    return (int)(((byte*)ptrToT1) - ((byte*)ptrToT0));
                }
            }
            """,
            cancellationToken);
    }

    [Test]
    public async Task Stackalloc01(CancellationToken cancellationToken)
    {
        await TestSingleCSharpSourceFixalis(
            """
            using System;

            namespace Example;

            public class Program
            {
                public unsafe void Something()
                {
                    lock (this)
                    {
                        int** x = stackalloc int*[32];
                        var y = **x;
                    }
                }
            }
            """,
            cancellationToken);
    }

    [Test]
    public async Task ImplicitInvocations(CancellationToken cancellationToken)
    {
        await TestSingleCSharpSourceFixalis(
            """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                private static readonly List<int> _values = new() { 1, 2, 3 };

                static Program()
                {
                    foreach (var value in _values)
                    {
                        Console.WriteLine(value);
                    }

                    var names = new List<string> { "a", "b" };
                    Console.WriteLine(names.Count);
                }
            }
            """,
            cancellationToken);
    }

    [Test]
    public async Task AsPointer(CancellationToken cancellationToken)
    {
        await TestSingleCSharpSourceFixalis(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public unsafe void Something(ref int x)
                {
                    var ptr = Unsafe.AsPointer(ref x);
                    fixed (char* value = string.Empty)
                    {
                        value[1] = (char)*(int*)ptr;
                    }
                }
            }
            """,
            cancellationToken);
    }
}

