// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class ConvertLongBodyToLocalFunctionCodeFixTests
    : BaseCodeFixTests<LongLambdaBodyAnalyzer, ConvertLongBodyToLocalFunctionCodeFix>
{
    public ConvertLongBodyToLocalFunctionCodeFixTests()
    {
        Test.CodeActionEquivalenceKey = ConvertLongBodyToLocalFunctionCodeFix.EquivalenceKey;
    }

    [Test]
    public async Task VarLambda_Converts()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Run(int value)
                {
                    var square = (int factor) => [|{
                        int doubled = value * factor;
                        int tripled = value * factor * 3;
                        int quadrupled = value * factor * 4;
                        int quintupled = value * factor * 5;
                        return doubled + tripled + quadrupled + quintupled;
                    }|];
                    return square(2);
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Run(int value)
                {
                    Func<int, int> square = Square;
                    int Square(int factor)
                    {
                        int doubled = value * factor;
                        int tripled = value * factor * 3;
                        int quadrupled = value * factor * 4;
                        int quintupled = value * factor * 5;
                        return doubled + tripled + quadrupled + quintupled;
                    }
                    return square(2);
                }
            }
            """);
    }

    [Test]
    public async Task TypedDelegateLambda_Converts()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = (int factor) => [|{
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    }|];

                    Console.WriteLine(square(1));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = Square;
                    int Square(int factor)
                    {
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    }

                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task AnonymousMethod_Converts()
    {
        var test = new CSharpCodeFixTest<
            LongAnonymousMethodBodyAnalyzer,
            ConvertLongBodyToLocalFunctionCodeFix,
            DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
            CodeActionEquivalenceKey = ConvertLongBodyToLocalFunctionCodeFix.EquivalenceKey,
        };

        await test.TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> multiplier = delegate (int factor) [|{
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    }|];

                    Console.WriteLine(multiplier(1));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> multiplier = Multiplier;
                    int Multiplier(int factor)
                    {
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    }

                    Console.WriteLine(multiplier(1));
                }
            }
            """);
    }

    [Test]
    public async Task BatchFix_TwoLambdas()
    {
        await TestBatchCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Run(int value)
                {
                    var first = (int factor) => [|{
                        int a = value + factor;
                        int b = value + factor + 1;
                        int c = value + factor + 2;
                        int d = value + factor + 3;
                        return a + b + c + d;
                    }|];
                    var second = (int factor) => [|{
                        int a = value + factor;
                        int b = value + factor + 1;
                        int c = value + factor + 2;
                        int d = value + factor + 3;
                        return a + b + c + d;
                    }|];
                    return first(1) + second(2);
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Run(int value)
                {
                    Func<int, int> first = First;
                    int First(int factor)
                    {
                        int a = value + factor;
                        int b = value + factor + 1;
                        int c = value + factor + 2;
                        int d = value + factor + 3;
                        return a + b + c + d;
                    }
                    Func<int, int> second = Second;
                    int Second(int factor)
                    {
                        int a = value + factor;
                        int b = value + factor + 1;
                        int c = value + factor + 2;
                        int d = value + factor + 3;
                        return a + b + c + d;
                    }
                    return first(1) + second(2);
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionTreeTarget_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            using System;
            using System.Linq.Expressions;

            namespace Example;

            public class Program
            {
                public Expression<Func<int, int>> Create()
                {
                    Expression<Func<int, int>> square = factor =>
                    {
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    };
                    return square;
                }
            }
            """,
            new LongLambdaBodyAnalyzer());

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task LambdaInFieldInitializer_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                private static readonly Func<int, int> Square = factor =>
                {
                    int first = factor;
                    int second = factor + 1;
                    int third = factor + 2;
                    int fourth = factor + 3;
                    return first + second + third + fourth;
                };
            }
            """,
            new LongLambdaBodyAnalyzer());

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task SimpleLambda_Converts()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = x => [|{
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }|];

                    Console.WriteLine(square(1));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = Square;
                    int Square(int x)
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }

                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task RefReadonlyLambdaParameter_Converts()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public delegate int RefReadonlyFunc(ref readonly int x);

            public class Program
            {
                public void Run()
                {
                    RefReadonlyFunc square = (ref readonly int x) => [|{
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }|];

                    int value = 1;
                    Console.WriteLine(square(value));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public delegate int RefReadonlyFunc(ref readonly int x);

            public class Program
            {
                public void Run()
                {
                    RefReadonlyFunc square = Square;
                    int Square(ref readonly int x)
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }

                    int value = 1;
                    Console.WriteLine(square(value));
                }
            }
            """);
    }

    [Test]
    public async Task LambdaInConstructorWithCollidingParameter_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public Program(int Square)
                {
                    Func<int, int> square = (int factor) =>
                    {
                        int first = factor;
                        int second = factor + 1;
                        int third = factor + 2;
                        int fourth = factor + 3;
                        return first + second + third + fourth;
                    };
                }
            }
            """,
            new LongLambdaBodyAnalyzer());

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task AnonymousTypeParameter_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var item = new { Value = 1 };
                    Consume(item, x =>
                    {
                        int first = x.Value;
                        int second = x.Value + 1;
                        int third = x.Value + 2;
                        int fourth = x.Value + 3;
                        Console.WriteLine(first + second + third + fourth);
                    });
                }

                private static void Consume<T>(T value, Action<T> action)
                {
                    action(value);
                }
            }
            """,
            new LongLambdaBodyAnalyzer());

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task RefLambdaParameter_Converts()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public delegate int RefFunc(ref int value);

            public class Program
            {
                public void Run()
                {
                    RefFunc square = (ref int x) => [|{
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }|];

                    int value = 1;
                    Console.WriteLine(square(ref value));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public delegate int RefFunc(ref int value);

            public class Program
            {
                public void Run()
                {
                    RefFunc square = Square;
                    int Square(ref int x)
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }

                    int value = 1;
                    Console.WriteLine(square(ref value));
                }
            }
            """);
    }

    [Test]
    public async Task InLambdaParameter_Converts()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public delegate int InFunc(in int value);

            public class Program
            {
                public void Run()
                {
                    InFunc square = (in int x) => [|{
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }|];

                    int value = 1;
                    Console.WriteLine(square(value));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public delegate int InFunc(in int value);

            public class Program
            {
                public void Run()
                {
                    InFunc square = Square;
                    int Square(in int x)
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }

                    int value = 1;
                    Console.WriteLine(square(value));
                }
            }
            """);
    }

    [Test]
    public async Task OutLambdaParameter_Converts()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public delegate bool OutFunc(out int value);

            public class Program
            {
                public void Run()
                {
                    OutFunc getter = (out int x) => [|{
                        x = 1;
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        return first + second + third > 0;
                    }|];

                    int value;
                    Console.WriteLine(getter(out value));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public delegate bool OutFunc(out int value);

            public class Program
            {
                public void Run()
                {
                    OutFunc getter = Getter;
                    bool Getter(out int x)
                    {
                        x = 1;
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        return first + second + third > 0;
                    }

                    int value;
                    Console.WriteLine(getter(out value));
                }
            }
            """);
    }

    [Test]
    public async Task WrappedVarInitializer_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    var square = new Func<int, int>((int x) =>
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    });
                    Console.WriteLine(square(1));
                }
            }
            """,
            new LongLambdaBodyAnalyzer());

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task InlineBlockStatement_OffersNoAction()
    {
        var actions = await CollectActionsAsync(
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    { var square = (int x) =>
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }; }
                }
            }
            """,
            new LongLambdaBodyAnalyzer());

        await Assert.That(actions).IsEmpty();
    }

    [Test]
    public async Task AssignmentToIdentifier_UsesAssignmentTargetName()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = x => x;
                    square = (int x) => [|{
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }|];
                    Console.WriteLine(square(1));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Func<int, int> square = x => x;
                    square = Square;
                    int Square(int x)
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }
                    Console.WriteLine(square(1));
                }
            }
            """);
    }

    [Test]
    public async Task ArgumentLambda_FallsBackToLocalName()
    {
        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Consume((int x) => [|{
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }|]);
                }

                private static void Consume(Func<int, int> callback)
                {
                    Console.WriteLine(callback(1));
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    Consume(Local);
                    int Local(int x)
                    {
                        int first = x;
                        int second = x + 1;
                        int third = x + 2;
                        int fourth = x + 3;
                        return first + second + third + fourth;
                    }
                }

                private static void Consume(Func<int, int> callback)
                {
                    Console.WriteLine(callback(1));
                }
            }
            """);
    }

    [Test]
    public async Task ActionTitles_UseTheSuggestedFunctionName()
    {
        var first = await CollectActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Run(int value)
                {
                    var square = (int factor) =>
                    {
                        int first = value * factor;
                        int second = value * factor * 2;
                        int third = value * factor * 3;
                        int fourth = value * factor * 4;
                        return first + second + third + fourth;
                    };
                    return square(2);
                }
            }
            """,
            new LongLambdaBodyAnalyzer());

        var second = await CollectActionsAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public int Run(int value)
                {
                    var transform = (int factor) =>
                    {
                        int first = value * factor;
                        int second = value * factor * 2;
                        int third = value * factor * 3;
                        int fourth = value * factor * 4;
                        return first + second + third + fourth;
                    };
                    return transform(2);
                }
            }
            """,
            new LongLambdaBodyAnalyzer());

        await Assert.That(first.Single().Title)
            .IsEqualTo("Convert to the local function 'Square'");
        await Assert.That(second.Single().Title)
            .IsEqualTo("Convert to the local function 'Transform'");
    }

    private static async Task<List<CodeAction>> CollectActionsAsync(
        string source,
        DiagnosticAnalyzer analyzer)
    {
        var (_, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            source,
            CancellationToken.None);

        var compilation = await document.Project.GetCompilationAsync(CancellationToken.None);
        var diagnostics = await compilation!
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync();

        var diagnostic = diagnostics.FirstOrDefault(
            static diagnostic => diagnostic.Id is "FXL0098" or "FXL0099");
        if (diagnostic is null)
        {
            return [];
        }

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new ConvertLongBodyToLocalFunctionCodeFix().RegisterCodeFixesAsync(context);
        return actions;
    }
}

