// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Semantic;
using Fixalis.Core.Utilities;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Diagnostics.CodeAnalysis;

namespace Fixalis.Tests.Core;

public class InstanceReferenceHelpersTests : BaseCompilationBasedTests
{
    [Test]
    public async Task AccessesOverParameter(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Example;

            public class Program
            {
                public void $$Method(C? value)
                {
                    var a = value.Compute(1, 2);

                    var x = value?.Compute(1, 2);
                    var y = value?.Self.Compute(1, 2);
                    var z = value?.Self?.Compute(1, 2);

                    var x1 = value?.Array[0]?.Compute(1, 2);
                    var y1 = value?.Array?[0]!.Compute(1, 2);
                    var z1 = value?.Array?[0]?.Compute(1, 2);
                    var y2 = value.Array?[0].Array[0]!.Array![0]!.Compute(1, 2);
                    var y3 = value.Array?[0].Array[0]!.Computes[0](1, 2);

                    const string computeName = nameof(C.Compute);
                }
            }

            public record class C(int A)
            {
                public C Self => this;
                public C[] Array => [this];
                public Func<int, int, int>[] Computes => [this.Compute];

                public int Compute(int a, int b)
                {
                    return a + b;
                }
            }
            """,
            expectInstanceReferences: false,
            cancellationToken);
    }

    [Test]
    public async Task StaticMemberUsages(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using System;

            namespace Example;

            public class Container
            {
                private static readonly int x = 1;
                private const int y = 4;

                private static int StaticProperty => 1;
                private static event Action? SomethingDoer;

                public void $$Method(int a, int b)
                {
                    int l = Value(a, b);
                    l += x;
                    l += y;
                    l += StaticProperty;

                    SomethingDoer?.Invoke();
                }

                private static int Value(int a, int b) => a + b;
            }
            """,
            expectInstanceReferences: false,
            cancellationToken);
    }

    [Test]
    public async Task InstanceFieldUsage(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using System;

            namespace Example;

            public class Container
            {
                public int _field = 1;

                public void $$Method(int a, int b)
                {
                    int l = Value(a, b);
                    l += _field;
                }

                private static int Value(int a, int b) => a + b;
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task InstancePropertyUsage(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using System;

            namespace Example;

            public class Container
            {
                public int Property => 1;

                public void $$Method(int a, int b)
                {
                    int l = Value(a, b);
                    l += Property;
                }

                private static int Value(int a, int b) => a + b;
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task InstanceEventUsage(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using System;

            namespace Example;

            public class Container
            {
                public event Func<int>? Event;

                public void $$Method(int a, int b)
                {
                    int l = Value(a, b);
                    l += Event?.Invoke() ?? 0;
                }

                private static int Value(int a, int b) => a + b;
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task InstanceMethodUsage(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using System;

            namespace Example;

            public class Container
            {
                public void $$Method(int a, int b)
                {
                    int l = Value(a, b);
                    l += GetHashCode();
                }

                private static int Value(int a, int b) => a + b;
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThis(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    this = false;
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInIf(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    if (true)
                    {
                        this = false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInForBody(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    for (int i = 0; i < 10; i++)
                    {
                        this = false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInForInitializers(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    for (int i = this.GetHashCode(); i < 10; i++)
                    {
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInForCondition(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    for (int i = 0; this is not null; i++)
                    {
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInForIncrementors(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    for (int i = 0; i < 10; this = true)
                    {
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInForEach(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    foreach (int x in [])
                    {
                        this = false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInForEachOverTuple(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using System.Collections.Generic;

            public class Program
            {
                public void $$Method()
                {
                    foreach ((var y, var yy) in (IReadOnlyList<int>)[this.ToString().Length])
                    {
                        this = false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInWhile(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    while (true)
                    {
                        this = false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInDoWhile(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    do
                    {
                        this = false;
                    }
                    while (true);
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInIfElseIfElse(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    if (true)
                    {
                        this = false;
                    }
                    else if (false)
                    {
                        this = false;
                    }
                    else
                    {
                        this = false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInSwitchStatement(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    switch (1)
                    {
                        case string:
                            this = false;
                            break;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInSwitchExpression(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    _ = 1 switch
                    {
                        string => this = false,
                        _ => false,
                    };
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AccessingThisInPatternInsideIf(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    if ("nothing" is string && this is not string)
                    {
                        // empty
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AccessingThisInPatternInsideWhile(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    while ("nothing" is string && this is not string)
                    {
                        // empty
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInSimpleBlock(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    {
                        this = false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task AssigningThisInDoubleBlock(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    {
                        {
                            this = false;
                        }
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task NothingOverUsingThis(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    using (this)
                    {
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task NothingOverUsingThisInStatement(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    using var _ = this;
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task NothingOverLockingOnThis(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    lock (this)
                    {
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task UsingThisAsMethodArgument(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method()
                {
                    var x = Result(this)?.Length;
                }

                private string? Result(object? value) => null;
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task UsingThisAsConditionallyInvokedMethodArgument(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program
            {
                public void $$Method(Program? p)
                {
                    var x = p?.Result(this);
                }

                private string? Result(object? value) => null;
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task UsingPrimaryConstructorParameter(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            public class Program(int parameter)
            {
                public void $$Method()
                {
                    var x = parameter + 1;
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    [Test]
    public async Task UsingNewExtensionParameter(CancellationToken cancellationToken)
    {
        await AssertDeclarationInstances<MethodDeclarationSyntax>(
            """
            using Microsoft.CodeAnalysis;
            using System;
            using System.Diagnostics.CodeAnalysis;
            
            public static class SyntaxExtensions
            {
                extension(SyntaxNode node)
                {
                    public bool $$BelongsToParentInPosition<TParent>(
                        Func<TParent, SyntaxNode?> position,
                        [NotNullWhen(true)]
                        out TParent? parent)
                        where TParent : SyntaxNode
                    {
                        if (node.Parent is TParent targetParent)
                        {
                            parent = targetParent;
                            return position(parent) == node;
                        }

                        parent = null;
                        return false;
                    }
                }
            }
            """,
            expectInstanceReferences: true,
            cancellationToken);
    }

    private static async Task AssertDeclarationInstances<TDeclarationSyntax>(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string code,
        bool expectInstanceReferences,
        CancellationToken cancellationToken)
        where TDeclarationSyntax : SyntaxNode
    {
        var span = MarkupParsingHelpers.GetSinglePositionOrSpan(code, out var source);

        var compilation = CreateCSharpCompilation(
            source,
            cancellationToken,
            out var tree);

        var declaration = await tree.FindSyntaxOverlappingSpan<TDeclarationSyntax>(span, cancellationToken);
        if (declaration is null)
        {
            Assert.Fail("The specified declaration could not be found");
            return;
        }

        var model = compilation.GetSemanticModel(tree);

        await Assert.That(
            InstanceReferenceHelpers.HasInstanceReferences(
                declaration, model, cancellationToken))
            .IsEqualTo(expectInstanceReferences);
    }
}

