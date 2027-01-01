// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;

namespace Fixalis.Tests.CodeFixes;

[InheritsTests]
public sealed class PassCancellationTokenCodeFixTests
    : BaseCodeFixTests<CancellationTokenNotPassedAnalyzer, PassCancellationTokenCodeFix>
{
    [Test]
    public async Task MethodParameter_IsPassed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation(cancellationToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedMethod_IsRewritten()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken) => SomeOperation([|default|]);

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken) => SomeOperation(cancellationToken);

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InstanceField_IsPassed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process()
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process()
                {
                    SomeOperation(_cancellationToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticField_IsPassedInStaticMethod()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private static readonly CancellationToken _cancellationToken = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation([|default|]);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private static readonly CancellationToken _cancellationToken = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation(_cancellationToken);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task Property_IsPassed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private CancellationToken CurrentCancellationToken { get; } = CancellationToken.None;

                public void Process()
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private CancellationToken CurrentCancellationToken { get; } = CancellationToken.None;

                public void Process()
                {
                    SomeOperation(CurrentCancellationToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ObjectCreationArgument_IsPassed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Worker
            {
                public Worker(CancellationToken cancellationToken)
                {
                }
            }

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process()
                {
                    var worker = new Worker([|default|]);
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Worker
            {
                public Worker(CancellationToken cancellationToken)
                {
                }
            }

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process()
                {
                    var worker = new Worker(_cancellationToken);
                }
            }
            """);
    }

    [Test]
    public async Task BatchInvocations_AllReceiveTheToken()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    First([|default|]);
                    Second([|default|]);
                }

                private void First(CancellationToken cancellationToken)
                {
                }

                private void Second(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    First(cancellationToken);
                    Second(cancellationToken);
                }

                private void First(CancellationToken cancellationToken)
                {
                }

                private void Second(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NoAccessibleToken_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process()
                {
                    SomeOperation(default);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task MultipleArguments_IsPassed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation(1, [|default|]);
                }

                private void SomeOperation(int value, CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation(1, cancellationToken);
                }

                private void SomeOperation(int value, CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task MethodWithOtherParameter_FieldIsPassed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process(int value)
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process(int value)
                {
                    SomeOperation(_cancellationToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task StaticMethod_SkipsInstanceMembers()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _instanceToken = CancellationToken.None;

                private CancellationToken InstanceProperty { get; } = CancellationToken.None;

                private static readonly CancellationToken _staticToken = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation([|default|]);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _instanceToken = CancellationToken.None;

                private CancellationToken InstanceProperty { get; } = CancellationToken.None;

                private static readonly CancellationToken _staticToken = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation(_staticToken);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task TwoAccessibleStaticTokens_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private static readonly CancellationToken _staticToken = CancellationToken.None;

                private static CancellationToken StaticProperty { get; } = CancellationToken.None;

                public static void Process()
                {
                    SomeOperation(default);
                }

                private static void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task TwoAccessibleTokens_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _cancellationToken = CancellationToken.None;

                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation(default);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InstanceTokenMember_IsRevealedOnce()
    {
        Test.NumberOfIncrementalIterations = 1;
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process()
                {
                    SomeOperation([|default|]);
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process()
                {
                    var sourceToken = _source.Token;
                    SomeOperation(sourceToken);
                    SomeOperation(sourceToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task InstanceTokenMember_UsesLfLineEndings()
    {
        Test.NumberOfIncrementalIterations = 1;
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        string source = """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process()
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """.Replace("\r\n", "\n");
        string fixedSource = """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process()
                {
                    var sourceToken = _source.Token;
                    SomeOperation(sourceToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """.Replace("\r\n", "\n");

        await TestCodeFixAsync(source, fixedSource);
    }

    [Test]
    public async Task ParameterTokenMember_IsRevealed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationTokenSource source)
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationTokenSource source)
                {
                    var sourceToken = source.Token;
                    SomeOperation(sourceToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NestedLambda_IsFixedInItsOwnScope()
    {
        Test.NumberOfIncrementalIterations = 2;
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation([|default|]);
                    Action action = () => SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System;
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation(cancellationToken);
                    Action action = () => SomeOperation(cancellationToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task DescendantWithTwoAccessibleTokens_IsLeftUntouched()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation([|default|]);
                    {
                        CancellationToken other = cancellationToken;
                        SomeOperation(default);
                    }
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    SomeOperation(cancellationToken);
                    {
                        CancellationToken other = cancellationToken;
                        SomeOperation(default);
                    }
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task PropertyAccessor_IsFixed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _token = CancellationToken.None;

                public bool IsCancelled
                {
                    get
                    {
                        SomeOperation([|default|]);
                        return false;
                    }
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _token = CancellationToken.None;

                public bool IsCancelled
                {
                    get
                    {
                        SomeOperation(_token);
                        return false;
                    }
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task LocalFunctionBody_IsFixed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    void Run()
                    {
                        SomeOperation([|default|]);
                    }

                    Run();
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                public void Process(CancellationToken cancellationToken)
                {
                    void Run()
                    {
                        SomeOperation(cancellationToken);
                    }

                    Run();
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task ExpressionBodiedProperty_IsFixed()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _token = CancellationToken.None;

                public bool IsCancelled => SomeOperation([|default|]);

                private bool SomeOperation(CancellationToken cancellationToken) => false;
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationToken _token = CancellationToken.None;

                public bool IsCancelled => SomeOperation(_token);

                private bool SomeOperation(CancellationToken cancellationToken) => false;
            }
            """);
    }

    [Test]
    public async Task RevealedLocalName_CollisionGetsSuffix()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process(int sourceToken)
                {
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process(int sourceToken)
                {
                    var sourceToken1 = _source.Token;
                    SomeOperation(sourceToken1);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }

    [Test]
    public async Task LeadingComment_StaysAboveRevealedLocal()
    {
        Test.CodeActionEquivalenceKey = PassCancellationTokenCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process()
                {
                    // reveal once
                    SomeOperation([|default|]);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """,
            """
            using System.Threading;

            namespace Example;

            public class Program
            {
                private readonly CancellationTokenSource _source = new();

                public void Process()
                {
                    // reveal once
                    var sourceToken = _source.Token;
                    SomeOperation(sourceToken);
                }

                private void SomeOperation(CancellationToken cancellationToken)
                {
                }
            }
            """);
    }
}

