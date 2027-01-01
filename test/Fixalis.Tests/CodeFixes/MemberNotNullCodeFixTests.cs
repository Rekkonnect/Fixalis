// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.CodeFixes;
using Fixalis.Tests.Analyzers.DiagnosticReporting;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using System.Collections.Immutable;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class MemberNotNullCodeFixTests
    : BaseCodeFixTests<NoOpAnalyzer, MemberNotNullCodeFix>
{
    public MemberNotNullCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = MemberNotNullCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task AddsMemberNotNullToAssigningMethod()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public {|CS8618:Program|}()
                {
                    InitializeKey();
                }

                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """,
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    InitializeKey();
                }

                [MemberNotNull(nameof(_key))]
                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """);
    }

    [Test]
    public async Task AnnotatesPropertyInitializerWithoutAddingUsing()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public {|CS8618:Program|}()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    Value = new object();
                }

                public object Value { get; set; }
            }
            """,
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                [MemberNotNull(nameof(Value))]
                private void Initialize()
                {
                    Value = new object();
                }

                public object Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task BatchAnnotatesInitializersInTwoDocuments()
    {
        var sources = new TestSourceFile[]
        {
            new("First.cs",
                """
                #nullable enable

                namespace Example;

                public class First
                {
                    private string _value;

                    public {|CS8618:First|}()
                    {
                        Initialize();
                    }

                    private void Initialize()
                    {
                        _value = "first";
                    }
                }
                """),
            new("Second.cs",
                """
                #nullable enable

                namespace Example;

                public class Second
                {
                    public {|CS8618:Second|}()
                    {
                        Initialize();
                    }

                    private void Initialize()
                    {
                        Value = "second";
                    }

                    public string Value { get; set; }
                }
                """),
        };

        var fixedSources = new TestSourceFile[]
        {
            new("First.cs",
                """
                using System.Diagnostics.CodeAnalysis;

                #nullable enable

                namespace Example;

                public class First
                {
                    private string _value;

                    public First()
                    {
                        Initialize();
                    }

                    [MemberNotNull(nameof(_value))]
                    private void Initialize()
                    {
                        _value = "first";
                    }
                }
                """),
            new("Second.cs",
                """
                using System.Diagnostics.CodeAnalysis;

                #nullable enable

                namespace Example;

                public class Second
                {
                    public Second()
                    {
                        Initialize();
                    }

                    [MemberNotNull(nameof(Value))]
                    private void Initialize()
                    {
                        Value = "second";
                    }

                    public string Value { get; set; }
                }
                """),
        };

        await TestBatchCodeFixAsync(sources, fixedSources);
    }

    [Test]
    public async Task MemberAlreadyAnnotated_NoDiagnostic()
    {
        await TestCodeAsync(
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                [MemberNotNull(nameof(Value))]
                private void Initialize()
                {
                    Value = string.Empty;
                }

                public string Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task ConditionalAssignment_OffersNoAction()
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    if (System.DateTime.Now.Year > 2000)
                    {
                        Value = "value";
                    }
                }

                public string Value { get; set; }
            }
            """,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
            var diagnostic = compilation!
                .GetDiagnostics()
                .Single(static d => d.Id == "CS8618");

            var actions = new List<CodeAction>();
            var context = new CodeFixContext(
                document,
                diagnostic,
                (action, _) => actions.Add(action),
                CancellationToken.None);

            await new MemberNotNullCodeFix().RegisterCodeFixesAsync(context);

            await Assert.That(actions).IsEmpty();
        }
    }

    [Test]
    public async Task MethodWithUnrelatedAttribute_AddsAnnotation()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                private string _key;

                public {|CS8618:Program|}()
                {
                    InitializeKey();
                }

                [Obsolete]
                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """,
            """
            #nullable enable

            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    InitializeKey();
                }

                [Obsolete]
                [MemberNotNull(nameof(_key))]
                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """);
    }

    [Test]
    public async Task MethodAnnotatedForOtherMember_AddsSecondAnnotation()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string _key;
                private string _other = string.Empty;

                public {|CS8618:Program|}()
                {
                    Initialize();
                }

                [MemberNotNull(nameof(_other))]
                private void Initialize()
                {
                    _key = "key";
                }
            }
            """,
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string _key;
                private string _other = string.Empty;

                public Program()
                {
                    Initialize();
                }

                [MemberNotNull(nameof(_other))]
                [MemberNotNull(nameof(_key))]
                private void Initialize()
                {
                    _key = "key";
                }
            }
            """);
    }

    [Test]
    public async Task OtherUsing_AppendsDirectiveAndAnnotates()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                private string _key;

                public {|CS8618:Program|}()
                {
                    InitializeKey();
                }

                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """,
            """
            #nullable enable

            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    InitializeKey();
                }

                [MemberNotNull(nameof(_key))]
                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """);
    }

    [Test]
    public async Task NonNilThenNullAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _key = "ok";
                    _key = GetMaybeNull();
                }

                private static string? GetMaybeNull() => null;

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task NullForgivingAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _key = null!;
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task SafeThenConditionalNullAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _key = "ok";
                    if (System.DateTime.Now.Year > 2000)
                    {
                        _key = null!;
                    }
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task NullableAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    Value = GetMaybeNull();
                }

                private static string? GetMaybeNull() => null;

                public string Value { get; set; }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task AssignmentToDifferentMember_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _other = string.Empty;

                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _other = "value";
                }

                public string Value { get; set; }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task CompoundOrCoalesceAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    Value ??= "value";
                }

                public string Value { get; set; }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task SimpleThenCoalesceAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    Value = "value";
                    Value ??= "fallback";
                }

                public string Value { get; set; }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task NestedAssignmentInValue_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _key = (_key = "inner") + "outer";
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task EarlyReturnBeforeAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    if (System.DateTime.Now.Year < 0)
                    {
                        return;
                    }

                    _key = "key";
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task DefaultLiteralAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _key = default;
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task DefaultExpressionAssignment_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _key = default(string);
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ByRefArgument_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    Assign(ref _key);
                }

                private static void Assign(ref string value)
                {
                    value = "key";
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task StaticField_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private static string _key;

                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _key = "key";
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ExpressionBodiedConstructor_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program() => Initialize();

                private void Initialize()
                {
                    _key = "key";
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task UnrelatedConstructorStatement_StillAnnotatesHelper()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public {|CS8618:Program|}()
                {
                    _ = 0;
                    InitializeKey();
                }

                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """,
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    _ = 0;
                    InitializeKey();
                }

                [MemberNotNull(nameof(_key))]
                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """);
    }

    [Test]
    public async Task DelegateInvocation_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            using System;

            namespace Example;

            public class Program
            {
                private string _key;
                private readonly Action _initialize;

                public Program()
                {
                    _initialize = InitializeKey;
                    _initialize();
                }

                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task LocalFunctionCallee_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    void Setup()
                    {
                        _key = "key";
                    }

                    Setup();
                }

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ExpressionBodiedHelper_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                public Program()
                {
                    Initialize();
                }

                private void Initialize() => _key = "key";

                private string _key;
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task DuplicateHelperCall_AnnotatesOnce()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public {|CS8618:Program|}()
                {
                    InitializeKey();
                    InitializeKey();
                }

                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """,
            """
            using System.Diagnostics.CodeAnalysis;

            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    InitializeKey();
                    InitializeKey();
                }

                [MemberNotNull(nameof(_key))]
                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """);
    }

    [Test]
    public async Task AlreadyAnnotatedHelper_OtherConstructorWarns_AnnotatesPlainHelper()
    {
        await TestCodeFixAsync(
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    InitializeAnnotated();
                }

                public {|CS8618:Program|}(int value)
                {
                    InitializePlain();
                }

                [MemberNotNull(nameof(_key))]
                private void InitializeAnnotated()
                {
                    _key = "key";
                }

                private void InitializePlain()
                {
                    _key = "key";
                }
            }
            """,
            """
            #nullable enable

            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    InitializeAnnotated();
                }

                public Program(int value)
                {
                    InitializePlain();
                }

                [MemberNotNull(nameof(_key))]
                private void InitializeAnnotated()
                {
                    _key = "key";
                }

                [MemberNotNull(nameof(_key))]
                private void InitializePlain()
                {
                    _key = "key";
                }
            }
            """);
    }

    [Test]
    public async Task PrefixIncrementWrite_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Counter
            {
                public static Counter operator ++(Counter value) => value;
            }

            public class Program
            {
                private Counter _value;

                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    ++_value;
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task PostfixIncrementWrite_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Counter
            {
                public static Counter operator ++(Counter value) => value;
            }

            public class Program
            {
                private Counter _value;

                public Program()
                {
                    Initialize();
                }

                private void Initialize()
                {
                    _value++;
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task TupleDeconstructionWrite_OffersNoAction()
    {
        var actions = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    Initialize(true);
                }

                private void Initialize(bool flag)
                {
                    string other = "";
                    if (flag)
                    {
                        (_key, other) = ("a", "b");
                    }

                    System.Console.WriteLine(other);
                }
            }
            """);

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task ActionTitles_UseTheMemberAndMethodNames()
    {
        var first = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _key;

                public Program()
                {
                    InitializeKey();
                }

                private void InitializeKey()
                {
                    _key = "key";
                }
            }
            """);

        var second = await RegisterCodeFixesAsync(
            """
            #nullable enable

            namespace Example;

            public class Program
            {
                private string _name;

                public Program()
                {
                    SetupName();
                }

                private void SetupName()
                {
                    _name = "name";
                }
            }
            """);

        await Assert.That(first.Single())
            .IsEqualTo("Add [MemberNotNull(nameof(_key))] to InitializeKey");
        await Assert.That(second.Single())
            .IsEqualTo("Add [MemberNotNull(nameof(_name))] to SetupName");
    }

    private static async Task<List<string>> RegisterCodeFixesAsync(string source)
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
            var diagnostic = compilation!
                .GetDiagnostics(CancellationToken.None)
                .Single(static diagnostic => diagnostic.Id is "CS8618");

            var actions = new List<string>();
            var context = new CodeFixContext(
                document,
                diagnostic,
                (action, _) => actions.Add(action.Title),
                CancellationToken.None);

            await new MemberNotNullCodeFix().RegisterCodeFixesAsync(context);

            return actions;
        }
    }
}

