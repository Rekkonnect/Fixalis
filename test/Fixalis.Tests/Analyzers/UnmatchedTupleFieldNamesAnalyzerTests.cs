// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnmatchedTupleFieldNamesAnalyzerTests
    : BaseDiagnosticTests<UnmatchedTupleFieldNamesAnalyzer>
{
    [Test]
    public async Task MismatchedFieldNames_Assignment_ReportsDiagnostic()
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
                public void Process()
                {
                    (int a, int b) source = (1, 2);
                    (int c, int d) target = [|source|];
                }
            }
            """);
    }

    [Test]
    public async Task MatchingFieldNames_NoDiagnostics()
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
                public void Process()
                {
                    (int a, int b) source = (1, 2);
                    (int a, int b) target = source;
                }
            }
            """);
    }

    [Test]
    public async Task UnnamedFields_NoDiagnostics()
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
                public void Process()
                {
                    (int, int) source = (1, 2);
                    (int, int) target = source;
                }
            }
            """);
    }

    [Test]
    public async Task ExplicitCast_NoDiagnostics()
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
                public void Process()
                {
                    (int a, int b) source = (1,2);
                    (int x, int y) target = ((int x, int y))source;
                }
            }
            """);
    }

    [Test]
    public async Task NoTuple_NoDiagnostics()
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
                public void Process()
                {
                    int source = 42;
                    int target = source;
                }
            }
            """);
    }

    [Test]
    public async Task MismatchedFieldNames_Return_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public (int x, int y) Process()
                {
                    (int a, int b) source = (1, 2);
                    return [|source|];
                }
            }
            """);
    }

    [Test]
    public async Task MismatchedNestedFieldNames_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    ((int a, int b), int c) source = ((1, 2), 3);
                    ((int x, int y), int z) target = [|source|];
                }
            }
            """);
    }

    [Test]
    public async Task NamedSourceUnnamedTarget_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) source = (1, 2);
                    (int, int) target = source;
                }
            }
            """);
    }

    [Test]
    public async Task MatchingFieldNames_Conversion_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) source = (1, 2);
                    (int a, int b) target = ((int a, int b))source;
                }
            }
            """);
    }

    [Test]
    public async Task DefaultValueConversion_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) target = default;
                }
            }
            """);
    }

    [Test]
    public async Task MultipleMismatches_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    (int a, int b) first = (1, 2);
                    (int c, int d) second = [|first|];

                    (int e, int f) third = (3, 4);
                    (int g, int h) fourth = [|third|];
                }
            }
            """);
    }

    [Test]
    public async Task MismatchedFieldNames_Argument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process((int a, int b) value)
                {
                    Consume([|value|]);
                }

                private void Consume((int c, int d) value)
                {
                }
            }
            """);
    }
}

