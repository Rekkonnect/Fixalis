// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class RedundantNamespaceAliasCodeFixTests
    : BaseCodeFixTests<RedundantNamespaceAliasAnalyzer, RedundantNamespaceAliasCodeFix>
{
    [Test]
    public async Task RedundantAliasWithImportedNamespace_RemovesUsing()
    {
        Test.CodeActionEquivalenceKey = RedundantNamespaceAliasCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using [|Exception|] = System.Exception;

            namespace Example;

            public class Program
            {
                public Exception Create() => new Exception();
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public Exception Create() => new Exception();
            }
            """);
    }

    [Test]
    public async Task UnusedRedundantAlias_RemovesUsing()
    {
        Test.CodeActionEquivalenceKey = RedundantNamespaceAliasCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using [|KeyNotFoundException|] = System.Collections.Generic.KeyNotFoundException;

            namespace Example;

            public class Program
            {
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
            }
            """);
    }

    [Test]
    public async Task MultipleRedundantAliases_RemovedInOneBatch()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = RedundantNamespaceAliasCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System;
            using [|String|] = System.String;
            using [|Exception|] = System.Exception;

            namespace Example;

            public class Program
            {
                public Exception Create() => new Exception();
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public Exception Create() => new Exception();
            }
            """);
    }

    [Test]
    public async Task AmbiguousWithoutAlias_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System;
            using Model;
            using Exception = System.Exception;

            namespace Example
            {
                public class Program
                {
                    public Exception Create() => new Exception();
                }
            }

            namespace Model
            {
                public class Exception
                {
                }
            }
            """);
    }

    [Test]
    public async Task RebindsToAnotherTypeWithoutAlias_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using Model;
            using Exception = System.Exception;

            namespace Example
            {
                public class Program
                {
                    public Exception Create() => new Exception();
                }
            }

            namespace Model
            {
                public class Exception
                {
                }
            }
            """);
    }

    [Test]
    public async Task UnresolvableWithoutAlias_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using KeyNotFoundException = System.Collections.Generic.KeyNotFoundException;

            namespace Example;

            public class Program
            {
                public KeyNotFoundException Create() => new KeyNotFoundException();
            }
            """);
    }

    [Test]
    public async Task RegularUsing_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
            }
            """);
    }

    private static async Task AssertRegistersNoCodeActionAsync(string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");

            var diagnostics = (await compilation
                    .WithAnalyzers([new RedundantNamespaceAliasAnalyzer()])
                    .GetAnalyzerDiagnosticsAsync(CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0027")
                .ToImmutableArray();

            await Assert.That(diagnostics.Length).IsEqualTo(1);

            var actions = new List<CodeAction>();
            var provider = new RedundantNamespaceAliasCodeFix();

            foreach (var diagnostic in diagnostics)
            {
                var context = new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None);

                await provider.RegisterCodeFixesAsync(context);
            }

            await Assert.That(actions).IsEmpty();
        }
    }
}

