// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class StaticDisposableFieldAnalyzerTests
    : BaseDiagnosticTests<StaticDisposableFieldAnalyzer>
{
    [Test]
    public async Task PrivateStaticField_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream [|Stream|] = new MemoryStream();
            }
            """);
    }

    [Test]
    public async Task ImplicitObjectCreation_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream [|Stream|] = new();
            }
            """);
    }

    [Test]
    public async Task NonDisposableType_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private static readonly object Value = new object();
            }
            """);
    }

    [Test]
    public async Task InstanceField_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private readonly MemoryStream Stream = new MemoryStream();
            }
            """);
    }

    [Test]
    public async Task FactoryInitializer_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream [|Stream|] = Create();

                private static MemoryStream Create() => new MemoryStream();
            }
            """);
    }

    [Test]
    public async Task FetchedField_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static MemoryStream Shared = new MemoryStream();

                private static readonly MemoryStream [|Stream|] = Shared;
            }
            """);
    }

    [Test]
    public async Task FetchedProperty_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static MemoryStream Current => new MemoryStream();

                private static readonly MemoryStream [|Stream|] = Current;
            }
            """);
    }

    [Test]
    public async Task InterfaceTypedField_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly IDisposable [|Stream|] = new MemoryStream();
            }
            """);
    }

    [Test]
    public async Task InterfaceDerivedTypedField_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public interface IResource : IDisposable
            {
            }

            public class Program
            {
                private static readonly IResource [|Resource|] = new ResourceImpl();

                private sealed class ResourceImpl : IResource
                {
                    public void Dispose()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceDeclaredStaticField_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public interface IHolder
            {
                static readonly MemoryStream [|Stream|] = new MemoryStream();
            }
            """);
    }

    [Test]
    public async Task NullInitializer_NoDiagnostic()
    {
        Test.CompilerDiagnostics = Microsoft.CodeAnalysis.Testing.CompilerDiagnostics.None;

        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream Stream = null!;
            }
            """);
    }

    [Test]
    public async Task DefaultInitializer_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream Stream = default;
            }
            """);
    }

    [Test]
    public async Task DefaultExpressionInitializer_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream Stream = default(MemoryStream);
            }
            """);
    }

    [Test]
    public async Task NoInitializer_NoDiagnostic()
    {
        Test.CompilerDiagnostics = Microsoft.CodeAnalysis.Testing.CompilerDiagnostics.None;

        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream Stream;
            }
            """);
    }

    [Test]
    public async Task NestedClassField_Reports()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                public class Nested
                {
                    private static readonly MemoryStream [|Stream|] = new MemoryStream();
                }
            }
            """);
    }

    [Test]
    public async Task TwoFields_ReportEach()
    {
        await TestCodeAsync(
            """
            using System;
            using System.IO;

            namespace Example;

            public class Program
            {
                private static readonly MemoryStream [|Input|] = new MemoryStream();
                private static readonly MemoryStream [|Output|] = new MemoryStream();
            }
            """);
    }
}

