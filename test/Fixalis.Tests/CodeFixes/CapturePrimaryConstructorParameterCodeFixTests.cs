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
public sealed class CapturePrimaryConstructorParameterCodeFixTests
    : BaseCodeFixTests<PrimaryConstructorCaptureAnalyzer, CapturePrimaryConstructorParameterCodeFix>
{
    public CapturePrimaryConstructorParameterCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = CapturePrimaryConstructorParameterCodeFix.EquivalenceKey;
        Test.CodeFixTestBehaviors = CodeFixTestBehaviors.SkipFixAllCheck;
    }

    [Test]
    public async Task ExpressionBodiedProperty_UsesAutoProperty()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                public int Value => [|value|];
            }
            """,
            """
            namespace Example;

            public class Program(int value)
            {
                public int Value { get; } = value;
            }
            """);
    }

    [Test]
    public async Task TwoExpressionBodiedProperties_UseAutoProperties()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                public int First => [|value|];

                public int Second => value;
            }
            """,
            """
            namespace Example;

            public class Program(int value)
            {
                public int First { get; } = value;

                public int Second { get; } = value;
            }
            """);
    }

    [Test]
    public async Task MethodBody_CapturesField()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program(string name)
            {
                public string Get()
                {
                    return [|name|];
                }
            }
            """,
            """
            namespace Example;

            public class Program(string name)
            {
                private readonly string _name = name;
                public string Get()
                {
                    return _name;
                }
            }
            """);
    }

    [Test]
    public async Task MixedReads_CaptureField()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                public int First => [|value|];

                public int Second => value + 1;
            }
            """,
            """
            namespace Example;

            public class Program(int value)
            {
                private readonly int _value = value;
                public int First => _value;

                public int Second => _value + 1;
            }
            """);
    }

    [Test]
    public async Task TwoParameters_CapturesSecondParameter()
    {
        await TestCodeFixAsync(
            """
            namespace Example;

            public class Program(int first, int second)
            {
                private readonly int _first = first;

                public int First => _first;

                public int Second => [|second|];
            }
            """,
            """
            namespace Example;

            public class Program(int first, int second)
            {
                private readonly int _first = first;

                public int First => _first;

                public int Second { get; } = second;
            }
            """);
    }

    [Test]
    public async Task ExistingField_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program(int value)
            {
                private readonly int _value = 1;

                public int Value => _value;

                public int Get() => value;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ActionTitles_UseActualParameterAndFieldNames()
    {
        var fieldActions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program(int count)
            {
                public int Get() => count;
            }
            """);

        var propertyActions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program(string label)
            {
                public string Label => label;
            }
            """);

        var multiPropertyActions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program(int total)
            {
                public int First => total;

                public int Second => total;
            }
            """);

        await Assert.That(fieldActions.Single().Title)
            .IsEqualTo("Capture 'count' in the field '_count'");
        await Assert.That(propertyActions.Single().Title)
            .IsEqualTo("Capture 'label' in the property initializer");
        await Assert.That(multiPropertyActions.Single().Title)
            .IsEqualTo("Capture 'total' in the property initializer");
    }

    private static async Task<List<CodeAction>> CollectActionsAsync(string source)
    {
        var (_, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
        var diagnostics = await compilation!
            .WithAnalyzers([new PrimaryConstructorCaptureAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        var diagnostic = diagnostics.Single(static d => d.Id == "FXL0097");

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new CapturePrimaryConstructorParameterCodeFix().RegisterCodeFixesAsync(context);
        return actions;
    }
}

