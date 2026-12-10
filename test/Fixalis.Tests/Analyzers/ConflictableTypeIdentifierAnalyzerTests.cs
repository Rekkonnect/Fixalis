// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class ConflictableTypeIdentifierAnalyzerTests
    : BaseDiagnosticTests<ConflictableTypeIdentifierAnalyzer>
{
    [Test]
    public async Task GlobalTypeWithImportedTypeConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            public class [|List|]
            {
            }
            """);
    }

    [Test]
    public async Task NamespacedTypeWithImportedTypeConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class [|List|]
            {
            }
            """);
    }

    [Test]
    public async Task NamespacedTypeWithDeclaredTypeConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace A
            {
                public class Marker
                {
                }
            }

            namespace B
            {
                using A;

                public class [|Marker|]
                {
                }
            }
            """);
    }

    [Test]
    public async Task CommonNameWithoutConflict_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task NamespacedTypeWithoutConflict_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace A
            {
                public class Marker
                {
                }
            }

            namespace B
            {
                public class Marker
                {
                }
            }
            """);
    }

    [Test]
    public async Task NamespaceNameOnly_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            public class Collections
            {
            }
            """);
    }

    [Test]
    public async Task NestedType_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            public class Outer
            {
                public class List
                {
                }
            }
            """);
    }

    [Test]
    public async Task GlobalUsingConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            global using System;

            public class [|Console|]
            {
            }
            """);
    }

    [Test]
    public async Task SystemConsoleConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            public class [|Console|]
            {
            }
            """);
    }

    [Test]
    public async Task SystemObjectConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            public class [|Object|]
            {
            }
            """);
    }

    [Test]
    public async Task ParentNamespaceConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace A
            {
                public class Marker
                {
                }
            }

            namespace A.B
            {
                public class [|Marker|]
                {
                }
            }
            """);
    }

    [Test]
    public async Task GlobalTypeConflictsWithNamespacedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace A
            {
                public class [|Marker|]
                {
                }
            }

            public class Marker
            {
            }
            """);
    }

    [Test]
    public async Task GlobalUsingInOtherFile_ReportsDiagnostic()
    {
        await TestCodeAsync(
            [
                """
                global using System;
                """,
                """
                public class [|Console|]
                {
                }
                """,
            ],
            CancellationToken.None);
    }

    [Test]
    public async Task MultipleConflictingTypes_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            public class [|Console|]
            {
            }

            public class [|Object|]
            {
            }
            """);
    }

    [Test]
    public async Task AliasUsing_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using Collections = System.Collections.Generic;

            public class List
            {
            }
            """);
    }

    [Test]
    public async Task StaticUsing_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using static System.Console;

            public class Console
            {
            }
            """);
    }
}

