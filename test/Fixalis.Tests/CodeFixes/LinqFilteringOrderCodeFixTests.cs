// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class LinqFilteringOrderCodeFixTests
    : BaseCodeFixTests<LinqFilteringOrderAnalyzer, LinqFilteringOrderCodeFix>
{
    [Test]
    public async Task OrderByThenWhere_MovesWhereBeforeSort()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.OrderBy(x => x).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = values.Where(x => x > 0).OrderBy(x => x);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task SelectThenWhere_FiltersBeforeProjection()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = [|values.Select(value => value.Length).Where(length => length > 3)|];
                    _ = result;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = values.Where(value => value.Length > 3).Select(value => value.Length);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task SelectThenWhereThenFirstOrDefault_FoldsFilterIntoProducingCall()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Name).Where(name => name.Length > 3)|].FirstOrDefault();
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return values.FirstOrDefault(sample => sample.Name.Length > 3)?.Name;
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """);
    }

    [Test]
    public async Task MultipleChains_FixAllMovesEveryFilter()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var first = [|values.OrderBy(x => x).Where(x => x > 0)|];
                    var second = [|values.OrderByDescending(x => x).Where(x => x < 0)|];
                    _ = first;
                    _ = second;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var first = values.Where(x => x > 0).OrderBy(x => x);
                    var second = values.Where(x => x < 0).OrderByDescending(x => x);
                    _ = first;
                    _ = second;
                }
            }
            """);
    }

    [Test]
    public async Task CanonicalOrder_NoChange()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = values.Where(value => value.Length > 3).OrderBy(value => value);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task ComputedProjection_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = values.Select(x => x * 2).Where(x => x > 0);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task GroupByThenWhere_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = values.GroupBy(x => x).Where(group => group.Count() > 1);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task IndexedPredicate_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = values.Select(value => value.Length).Where((length, index) => index > 2);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task OrderByThenByThenWhere_MovesBeforeSortChain()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = [|values.OrderBy(x => x).ThenBy(x => x).Where(x => x > 0)|];
                    _ = result;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = values.Where(x => x > 0).OrderBy(x => x).ThenBy(x => x);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task MethodGroupSelector_RegistersNoCodeAction()
    {
        // A method-group lambda body only binds when the projection type is the
        // matching delegate type; otherwise the compiler rejects the chain
        // before the analyzer sees an Enumerable.Where invocation.
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<Sample> values)
                {
                    var result = values.Select<Sample, Func<string>>(sample => sample.ToString).Where(selector => selector.Method.Name.Length > 3);
                    _ = result;
                }
            }

            public class Sample
            {
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task IdentitySelect_IgnoredPredicate_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> numbers)
                {
                    var result = numbers.Select(x => x).Where(_ => true);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task PredicateSubstitutionDisallowedPositions_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> numbers)
                {
                    var byName = numbers.Select(x => x).Where(p => nameof(p).Length > 0);
                    var assignment = numbers.Select(x => x).Where(p => (p = 1) > 0);
                    var outArgument = numbers.Select(x => x).Where(p => int.TryParse("1", out p) && p > 0);
                    var refArgument = numbers.Select(x => x).Where(p => Check(ref p));
                    var prefix = numbers.Select(x => x).Where(p => ++p > 0);
                    var postfix = numbers.Select(x => x).Where(p => p++ > 0);
                    _ = byName;
                    _ = assignment;
                    _ = outArgument;
                    _ = refArgument;
                    _ = prefix;
                    _ = postfix;
                }

                private static bool Check(ref int value) => value > 0;
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(6);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ParenthesizedLambdas_FiltersBeforeProjection()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = [|values.Select((value) => value.Length).Where((length) => length > 3)|];
                    _ = result;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = values.Where(value => value.Length > 3).Select((value) => value.Length);
                    _ = result;
                }
            }
            """);
    }

    [Test]
    public async Task SelectorConflictingName_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values, int value)
                {
                    var result = values.Select(value => value.Length).Where(length => length > value);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task IndexedSelect_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> numbers)
                {
                    var result = numbers.Select((value, index) => value * index).Where(x => x > 0);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ValueTypeMember_FirstOrDefault_DoesNotFold()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(s => s.Value).Where(v => v > 3)|].FirstOrDefault();
                }
            }

            public class Sample
            {
                public int Value { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<Sample> values)
                {
                    return values.Where(s => s.Value > 3).Select(s => s.Value).FirstOrDefault();
                }
            }

            public class Sample
            {
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task StructElementValueTypeMember_FirstOrDefault_DoesNotFold()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(s => s.Value).Where(v => v > 3)|].FirstOrDefault();
                }
            }

            public struct Sample
            {
                public int Value { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<Sample> values)
                {
                    return values.Where(s => s.Value > 3).Select(s => s.Value).FirstOrDefault();
                }
            }

            public struct Sample
            {
                public int Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task ConsumedFirstOrDefault_MemberAccess_MovesInsteadOfFolding()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Name).Where(name => name.Length > 3)|].FirstOrDefault().Length;
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<Sample> values)
                {
                    return values.Where(sample => sample.Name.Length > 3).Select(sample => sample.Name).FirstOrDefault().Length;
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """);
    }

    [Test]
    public async Task ConsumedFirstOrDefault_ElementAccess_MovesInsteadOfFolding()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public char Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Name).Where(name => name.Length > 3)|].FirstOrDefault()[0];
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public char Process(IEnumerable<Sample> values)
                {
                    return values.Where(sample => sample.Name.Length > 3).Select(sample => sample.Name).FirstOrDefault()[0];
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """);
    }

    [Test]
    public async Task ConsumedFirstOrDefault_ConditionalAccess_MovesInsteadOfFolding()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int? Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Name).Where(name => name.Length > 3)|].FirstOrDefault()?.Length;
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int? Process(IEnumerable<Sample> values)
                {
                    return values.Where(sample => sample.Name.Length > 3).Select(sample => sample.Name).FirstOrDefault()?.Length;
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """);
    }

    [Test]
    public async Task ConsumedFirstOrDefault_OuterInvocation_MovesInsteadOfFolding()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Callback).Where(callback => callback.Method.Name.Length > 3)|].FirstOrDefault()();
                }
            }

            public class Sample
            {
                public Func<string> Callback { get; set; } = () => string.Empty;
            }
            """,
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string Process(IEnumerable<Sample> values)
                {
                    return values.Where(sample => sample.Callback.Method.Name.Length > 3).Select(sample => sample.Callback).FirstOrDefault()();
                }
            }

            public class Sample
            {
                public Func<string> Callback { get; set; } = () => string.Empty;
            }
            """);
    }

    [Test]
    public async Task CustomFirstOrDefault_MovesInsteadOfFolding()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public static class CustomExtensions
            {
                public static string? FirstOrDefault(this IEnumerable<string> source)
                {
                    foreach (var value in source)
                    {
                        return value;
                    }

                    return null;
                }
            }

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Name).Where(name => name.Length > 3)|].FirstOrDefault();
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public static class CustomExtensions
            {
                public static string? FirstOrDefault(this IEnumerable<string> source)
                {
                    foreach (var value in source)
                    {
                        return value;
                    }

                    return null;
                }
            }

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return values.Where(sample => sample.Name.Length > 3).Select(sample => sample.Name).FirstOrDefault();
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """);
    }

    [Test]
    public async Task FirstOrDefaultWithArgument_MovesInsteadOfFolding()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Name).Where(name => name.Length > 3)|].FirstOrDefault(name => name.Length > 5);
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return values.Where(sample => sample.Name.Length > 3).Select(sample => sample.Name).FirstOrDefault(name => name.Length > 5);
                }
            }

            public class Sample
            {
                public string? Name { get; set; }
            }
            """);
    }

    [Test]
    public async Task IdentitySelect_FirstOrDefault_MovesInsteadOfFolding()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<int> numbers)
                {
                    return [|numbers.Select(x => x).Where(x => x > 3)|].FirstOrDefault();
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public int Process(IEnumerable<int> numbers)
                {
                    return numbers.Where(x => x > 3).Select(x => x).FirstOrDefault();
                }
            }
            """);
    }

    [Test]
    public async Task FieldMember_FirstOrDefault_Folds()
    {
        Test.CodeActionEquivalenceKey = LinqFilteringOrderCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return [|values.Select(sample => sample.Name).Where(name => name.Length > 3)|].FirstOrDefault();
                }
            }

            public class Sample
            {
                public string? Name;
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public string? Process(IEnumerable<Sample> values)
                {
                    return values.FirstOrDefault(sample => sample.Name.Length > 3)?.Name;
                }
            }

            public class Sample
            {
                public string? Name;
            }
            """);
    }

    [Test]
    public async Task StatementLambdaSelector_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = values.Select(value => { return value.Length; }).Where(length => length > 3);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task TypedParenthesizedLambda_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = values.Select((string value) => value.Length).Where(length => length > 3);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task SortOrProjectionAfterTransform_DoesNotPartiallyMove()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = values.Select(x => x * 2).OrderBy(x => x).Where(x => x > 0);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task StaticSelectOverload_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = Enumerable.Select(values, x => x * 2).Where(x => x > 0);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task StaticImportedSelect_RegistersNoCodeAction()
    {
        // C# does not import extension methods through using static, so an
        // unqualified Select(...) cannot bind to Enumerable. Importing the type
        // through an alias is the valid static-import shape that still calls
        // Enumerable.Select statically.
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;
            using LinqEnumerable = System.Linq.Enumerable;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<int> values)
                {
                    var result = LinqEnumerable.Select(values, x => x * 2).Where(x => x > 0);
                    _ = result;
                }
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task MethodGroupPredicate_RegistersNoCodeAction()
    {
        var (diagnostics, actions) = await AnalyzeAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public class Program
            {
                public void Process(IEnumerable<string> values)
                {
                    var result = values.Select(value => value.Length).Where(IsLong);
                    _ = result;
                }

                private static bool IsLong(int value) => value > 3;
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(1);
        await Assert.That(actions).IsEmpty();
    }

    private static async Task<(
        ImmutableArray<Diagnostic> Diagnostics,
        List<CodeAction> Actions)> AnalyzeAsync(string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");

            var compilationWithAnalyzers = compilation.WithAnalyzers(
                [new LinqFilteringOrderAnalyzer()]);

            var diagnostics = (await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync(
                    CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0048")
                .ToImmutableArray();

            var actions = new List<CodeAction>();
            var provider = new LinqFilteringOrderCodeFix();

            foreach (var diagnostic in diagnostics)
            {
                var context = new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None);

                await provider.RegisterCodeFixesAsync(context);
            }

            return (diagnostics, actions);
        }
    }
}

