// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

namespace Fixalis.Tests.Analyzers.DiagnosticReporting;

[InheritsTests]
public sealed class EveryInvocationAnalyzerTests
    : BaseDiagnosticTests<EveryInvocationAnalyzer>
{
    [Test]
    public async Task SimpleExamples()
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
                public void BlockingWaiting()
                {
                    Task.[|Delay(1000)|]?.[|Wait()|];
                }

                public static IEnumerable<string> Filtering()
                {
                    return Enumerable.[|Range(0, 100)|]
                        .[|Select(static s => s.[|ToString()|])|]
                        .[|Where(static s => s?.[|EndsWith("9")|] is true)|]
                        .[|ToList()|]
                        ;
                }
            }
            """);
    }
}

