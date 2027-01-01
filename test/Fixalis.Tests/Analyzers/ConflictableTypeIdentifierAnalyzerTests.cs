// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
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

            public class List
            {
            }

            public class Consumer
            {
                public [|List|] Values { get; }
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

            public class List
            {
            }

            public class Consumer
            {
                public [|List|] Values { get; }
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

                public class Marker
                {
                }

                public class Consumer
                {
                    public [|Marker|] Value { get; }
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
                public Program Instance { get; }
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

                public class Consumer
                {
                    public Marker Value { get; }
                }
            }

            namespace B
            {
                public class Marker
                {
                }

                public class Consumer
                {
                    public Marker Value { get; }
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

            public class Consumer
            {
                public Collections Value { get; }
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

                public List Values { get; }
            }
            """);
    }

    [Test]
    public async Task GlobalUsingConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            global using System;

            public class Console
            {
            }

            public class Consumer
            {
                public [|Console|] Output { get; }
            }
            """);
    }

    [Test]
    public async Task SystemConsoleConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            public class Console
            {
            }

            public class Consumer
            {
                public [|Console|] Output { get; }
            }
            """);
    }

    [Test]
    public async Task SystemObjectConflict_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            public class Object
            {
            }

            public class Consumer
            {
                public [|Object|] Root { get; }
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
                public class Marker
                {
                }

                public class Consumer
                {
                    public [|Marker|] Value { get; }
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
                public class Marker
                {
                }

                public class Consumer
                {
                    public [|Marker|] Value { get; }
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
                public class Console
                {
                }

                public class Consumer
                {
                    public [|Console|] Output { get; }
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

            public class Console
            {
            }

            public class Object
            {
            }

            public class Consumer
            {
                public [|Console|] Output { get; }

                public [|Object|] Root { get; }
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

            public class Consumer
            {
                public Collections.List<int> Values { get; }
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

            public class Consumer
            {
                public Console Output { get; }
            }
            """);
    }

    [Test]
    public async Task ConflictingTypesFromDifferentUsings_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Extras
            {
                public class List
                {
                }
            }

            namespace Example
            {
                using Extras;

                public class Consumer
                {
                    public [|List|] Values { get; }
                }
            }
            """);
    }

    [Test]
    public async Task FullyQualifiedUsage_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            public class List
            {
            }

            public class Consumer
            {
                public System.Collections.Generic.List<int> Values { get; }
            }
            """);
    }

    [Test]
    public async Task ConstructedGenericUsageWithoutConflict_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            public class Consumer
            {
                public List<int> Values { get; }
            }
            """);
    }

    [Test]
    public async Task VarUsageOfConflictingType_ReportsOnlyTheTypeUsage()
    {
        await TestCodeAsync(
            """
            using System;

            public class Object
            {
            }

            public class Consumer
            {
                private void Consume()
                {
                    var value = new [|Object|]();
                }
            }
            """);
    }

    [Test]
    public async Task DefinitionsOnly_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            public class Console
            {
            }

            public class Object
            {
            }
            """);
    }
}

