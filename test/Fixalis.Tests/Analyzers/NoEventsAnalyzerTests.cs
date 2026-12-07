// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class NoEventsAnalyzerTests
    : BaseDiagnosticTests<NoEventsAnalyzer>
{
    [Test]
    public async Task EventField_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public event EventHandler? [|Changed|];
            }
            """);
    }

    [Test]
    public async Task CustomEvent_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public event EventHandler [|Changed|]
                {
                    add { }
                    remove { }
                }
            }
            """);
    }

    [Test]
    public async Task InterfaceEvent_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public interface IProgram
            {
                event EventHandler [|Changed|];
            }
            """);
    }

    [Test]
    public async Task NestedTypeEvent_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    public event EventHandler? [|Changed|];
                }
            }
            """);
    }

    [Test]
    public async Task NoEvent_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task Field_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Program
            {
                public int Value;
            }
            """);
    }

    [Test]
    public async Task MultipleEvents_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public event EventHandler? [|Changed|];
                public event EventHandler? [|Closed|];
            }
            """);
    }
}

