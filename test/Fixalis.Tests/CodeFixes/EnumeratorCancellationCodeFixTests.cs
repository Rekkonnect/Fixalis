// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.CodeFixes;
using Fixalis.Tests.Analyzers.DiagnosticReporting;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class EnumeratorCancellationCodeFixTests
    : BaseCodeFixTests<NoOpAnalyzer, EnumeratorCancellationCodeFix>
{
    public EnumeratorCancellationCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = EnumeratorCancellationCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task AddsAttributeAndUsing()
    {
        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> {|CS8425:Stream|}(CancellationToken cancellationToken)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> Stream([EnumeratorCancellation] CancellationToken cancellationToken)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """);
    }

    [Test]
    public async Task AddsAttributeWhenTheNamespaceIsAlreadyImported()
    {
        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> {|CS8425:Numbers|}(CancellationToken cancellationToken = default)
                {
                    await Task.Yield();
                    yield return 2;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> Numbers([EnumeratorCancellation] CancellationToken cancellationToken = default)
                {
                    await Task.Yield();
                    yield return 2;
                }
            }
            """);
    }

    [Test]
    public async Task AddsAttributeToLocalIterator()
    {
        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void Run(CancellationToken outer)
                {
                    async IAsyncEnumerable<int> {|CS8425:Local|}(CancellationToken cancellationToken)
                    {
                        await Task.Yield();
                        yield return 1;
                    }

                    _ = Local(outer);
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public void Run(CancellationToken outer)
                {
                    async IAsyncEnumerable<int> Local([EnumeratorCancellation] CancellationToken cancellationToken)
                    {
                        await Task.Yield();
                        yield return 1;
                    }

                    _ = Local(outer);
                }
            }
            """);
    }

    [Test]
    public async Task BatchAddsAttributeInTwoDocuments()
    {
        var sources = new TestSourceFile[]
        {
            new("First.cs",
                """
                using System.Collections.Generic;
                using System.Threading;
                using System.Threading.Tasks;

                namespace Example;

                public class First
                {
                    public async IAsyncEnumerable<int> {|CS8425:Stream|}(CancellationToken cancellationToken)
                    {
                        await Task.Yield();
                        yield return 1;
                    }
                }
                """),
            new("Second.cs",
                """
                using System.Collections.Generic;
                using System.Threading;
                using System.Threading.Tasks;

                namespace Example;

                public class Second
                {
                    public async IAsyncEnumerable<int> {|CS8425:Other|}(CancellationToken cancellationToken)
                    {
                        await Task.Yield();
                        yield return 2;
                    }
                }
                """),
        };

        var fixedSources = new TestSourceFile[]
        {
            new("First.cs",
                """
                using System.Collections.Generic;
                using System.Threading;
                using System.Threading.Tasks;
                using System.Runtime.CompilerServices;

                namespace Example;

                public class First
                {
                    public async IAsyncEnumerable<int> Stream([EnumeratorCancellation] CancellationToken cancellationToken)
                    {
                        await Task.Yield();
                        yield return 1;
                    }
                }
                """),
            new("Second.cs",
                """
                using System.Collections.Generic;
                using System.Threading;
                using System.Threading.Tasks;
                using System.Runtime.CompilerServices;

                namespace Example;

                public class Second
                {
                    public async IAsyncEnumerable<int> Other([EnumeratorCancellation] CancellationToken cancellationToken)
                    {
                        await Task.Yield();
                        yield return 2;
                    }
                }
                """),
        };

        await TestCodeFixAsync(sources, fixedSources);
    }

    [Test]
    public async Task AttributeAlreadyPresent_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> Stream([EnumeratorCancellation] CancellationToken cancellationToken)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """);
    }

    [Test]
    public async Task TwoTokenParameters_OffersNoAction()
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> Stream(
                    CancellationToken first,
                    CancellationToken second)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
            var diagnostic = compilation!
                .GetDiagnostics()
                .Single(static candidate => candidate.Id == "CS8425");

            var actions = new List<CodeAction>();
            var context = new CodeFixContext(
                document,
                diagnostic,
                (action, _) => actions.Add(action),
                CancellationToken.None);

            await new EnumeratorCancellationCodeFix().RegisterCodeFixesAsync(context);

            await Assert.That(actions).IsEmpty();
        }
    }

    private static async Task<List<string>> CollectActionTitlesAsync(string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
            var diagnostic = compilation!
                .GetDiagnostics()
                .Single(static candidate => candidate.Id == "CS8425");

            var actions = new List<CodeAction>();
            var context = new CodeFixContext(
                document,
                diagnostic,
                (action, _) => actions.Add(action),
                CancellationToken.None);

            await new EnumeratorCancellationCodeFix().RegisterCodeFixesAsync(context);
            return actions.Select(static action => action.Title).ToList();
        }
    }

    [Test]
    public async Task ActionTitles_UseTheTokenParameterName()
    {
        var first = await CollectActionTitlesAsync(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> Stream(CancellationToken cancellationToken)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """);

        var second = await CollectActionTitlesAsync(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> Stream(CancellationToken stoppingToken)
                {
                    await Task.Yield();
                    yield return 1;
                }
            }
            """);

        await Assert.That(first.Single())
            .IsEqualTo("Add [EnumeratorCancellation] to 'cancellationToken'");
        await Assert.That(second.Single())
            .IsEqualTo("Add [EnumeratorCancellation] to 'stoppingToken'");
    }

    [Test]
    public async Task AddsAttributeAfterOrdinaryParameters()
    {
        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> {|CS8425:Stream|}(int id, CancellationToken cancellationToken)
                {
                    await Task.Yield();
                    yield return id;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public async IAsyncEnumerable<int> Stream(int id, [EnumeratorCancellation] CancellationToken cancellationToken)
                {
                    await Task.Yield();
                    yield return id;
                }
            }
            """);
    }

    [Test]
    public async Task AddsUsingWhenTheFileHasNoUsings()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program
            {
                public async System.Collections.Generic.IAsyncEnumerable<int> {|CS8425:Stream|}(System.Threading.CancellationToken cancellationToken)
                {
                    await System.Threading.Tasks.Task.Yield();
                    yield return 1;
                }
            }
            """,
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public async System.Collections.Generic.IAsyncEnumerable<int> Stream([EnumeratorCancellation] System.Threading.CancellationToken cancellationToken)
                {
                    await System.Threading.Tasks.Task.Yield();
                    yield return 1;
                }
            }
            """);
    }
}

