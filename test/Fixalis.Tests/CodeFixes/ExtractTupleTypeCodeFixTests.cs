// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class ExtractTupleTypeCodeFixTests
    : BaseCodeFixTests<AvoidTuplesAnalyzer, ExtractTupleTypeCodeFix>
{
    [Test]
    public async Task Parameter_ExtractsRecordStructNamedAfterTheParameter()
    {
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process([|(int Id, string Text)|] entry)
                        {
                        }
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process(Entry entry)
                        {
                        }
                    }
                    """),
                new("Example/Entry.cs",
                    """
                    namespace Example;

                    public record struct Entry(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task Field_InfersTheFieldNames()
    {
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public [|(int, string)|] pair = (1, "a");
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public Pair pair = new Pair(1, "a");
                    }
                    """),
                new("Example/Pair.cs",
                    """
                    namespace Example;

                    public record struct Pair(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task ReturnType_NamesTheTypeAfterTheMethod()
    {
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public [|(int, string)|] Values()
                        {
                            return (1, "a");
                        }
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public Values Values()
                        {
                            return new Values(1, "a");
                        }
                    }
                    """),
                new("Example/Values.cs",
                    """
                    namespace Example;

                    public record struct Values(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task Usages_ShareOneTypeInTheDeepestCommonNamespace()
    {
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Alpha/First.cs",
                    """
                    namespace Example.Alpha;

                    public class First
                    {
                        public [|(int, string)|] Values { get; set; }

                        public [|(int, string)|] Make()
                        {
                            return (1, "a");
                        }
                    }
                    """),
                new("Example/Beta/Second.cs",
                    """
                    namespace Example.Beta;

                    public class Second
                    {
                        public void Process([|(int, string)|] value)
                        {
                        }
                    }
                    """),
            ],
            [
                new("Example/Alpha/First.cs",
                    """
                    namespace Example.Alpha;

                    public class First
                    {
                        public Values Values { get; set; }

                        public Values Make()
                        {
                            return new Values(1, "a");
                        }
                    }
                    """),
                new("Example/Beta/Second.cs",
                    """
                    namespace Example.Beta;

                    public class Second
                    {
                        public void Process(Values value)
                        {
                        }
                    }
                    """),
                new("Example/Values.cs",
                    """
                    namespace Example;

                    public record struct Values(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task ImplicitDeclaration_RewritesTheVarAndTheLiteral()
    {
        // FXL0021 reports the implicit declaration from an operation action,
        // which the harness treats as a compilation diagnostic.
        Test.CodeFixTestBehaviors = CodeFixTestBehaviors.SkipLocalDiagnosticCheck;
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process()
                        {
                            [|var|] pair = (1, "a");
                            System.Console.WriteLine(pair.Item1);
                        }
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process()
                        {
                            Pair pair = new Pair(1, "a");
                            System.Console.WriteLine(pair.Id);
                        }
                    }
                    """),
                new("Example/Pair.cs",
                    """
                    namespace Example;

                    internal record struct Pair(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task CastTuple_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public object Create() => ((int Id, string Text))(1, "a");
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ImplicitForeach_RewritesVarAndTupleUsage()
    {
        Test.CodeFixTestBehaviors = CodeFixTestBehaviors.SkipLocalDiagnosticCheck;
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process()
                        {
                            foreach ([|var|] entry in Entries())
                            {
                                System.Console.WriteLine(entry.Item1);
                            }
                        }

                        public System.Collections.Generic.IEnumerable<[|(int Id, string Text)|]> Entries()
                        {
                            yield return (1, "a");
                        }
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process()
                        {
                            foreach (Entry entry in Entries())
                            {
                                System.Console.WriteLine(entry.Id);
                            }
                        }

                        public System.Collections.Generic.IEnumerable<Entry> Entries()
                        {
                            yield return new Entry(1, "a");
                        }
                    }
                    """),
                new("Example/Entry.cs",
                    """
                    namespace Example;

                    public record struct Entry(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task OutVarDeclaration_RewritesVarAndTupleUsage()
    {
        Test.CodeFixTestBehaviors = CodeFixTestBehaviors.SkipLocalDiagnosticCheck;
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process()
                        {
                            if (TryRead(out [|var|] entry))
                            {
                                System.Console.WriteLine(entry.Item1);
                            }
                        }

                        public bool TryRead(out [|(int Id, string Text)|] entry)
                        {
                            entry = (1, "text");
                            return true;
                        }
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Program
                    {
                        public void Process()
                        {
                            if (TryRead(out Process entry))
                            {
                                System.Console.WriteLine(entry.Id);
                            }
                        }

                        public bool TryRead(out Process entry)
                        {
                            entry = new Process(1, "text");
                            return true;
                        }
                    }
                    """),
                new("Example/Process.cs",
                    """
                    namespace Example;

                    public record struct Process(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task VarHoldingTupleArray_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public void Process()
                {
                    var pairs = new[] { (1, "a") };
                    _ = pairs;
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task InterfaceMemberWithImplicitPublicAccessibility_GeneratesPublicRecord()
    {
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/IService.cs",
                    """
                    namespace Example;

                    public interface IService
                    {
                        void Process([|(int Id, string Text)|] entry);
                    }
                    """)
            ],
            [
                new("Example/IService.cs",
                    """
                    namespace Example;

                    public interface IService
                    {
                        void Process(Entry entry);
                    }
                    """),
                new("Example/Entry.cs",
                    """
                    namespace Example;

                    public record struct Entry(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task ExistingTypeNameCollision_AppendsSuffix()
    {
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Entry
                    {
                    }

                    public class Program
                    {
                        public void Process([|(int Id, string Text)|] entry)
                        {
                        }
                    }
                    """)
            ],
            [
                new("Example/Program.cs",
                    """
                    namespace Example;

                    public class Entry
                    {
                    }

                    public class Program
                    {
                        public void Process(Entry2 entry)
                        {
                        }
                    }
                    """),
                new("Example/Entry2.cs",
                    """
                    namespace Example;

                    public record struct Entry2(int Id, string Text);

                    """),
            ]);
    }

    [Test]
    public async Task GlobalNamespaceUsage_GeneratesTypeWithoutNamespace()
    {
        Test.CodeActionEquivalenceKey = ExtractTupleTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            [
                new("Program.cs",
                    """
                    public class Program
                    {
                        public void Process([|(int Id, string Text)|] entry)
                        {
                        }
                    }
                    """)
            ],
            [
                new("Program.cs",
                    """
                    public class Program
                    {
                        public void Process(Entry entry)
                        {
                        }
                    }
                    """),
                new("Entry.cs",
                    """
                    public record struct Entry(int Id, string Text);

                    """),
            ]);
    }

    private static async Task<List<CodeAction>> CollectActionsAsync(string source)
    {
        var (_, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
        var diagnostics = await compilation!
            .WithAnalyzers([new AvoidTuplesAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        var diagnostic = diagnostics.FirstOrDefault(
            static diagnostic => diagnostic.Id == "FXL0021");
        if (diagnostic is null)
        {
            throw new InvalidOperationException(
                "The fixture no longer reports FXL0021, so the refusal is untested.");
        }

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new ExtractTupleTypeCodeFix().RegisterCodeFixesAsync(context);
        return actions;
    }

}

