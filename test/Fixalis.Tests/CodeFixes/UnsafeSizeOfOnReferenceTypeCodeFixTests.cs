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
public sealed class UnsafeSizeOfOnReferenceTypeCodeFixTests
    : BaseCodeFixTests<UnsafeSizeOfOnReferenceTypeAnalyzer, UnsafeSizeOfOnReferenceTypeCodeFix>
{
    [Test]
    public async Task UnsafeSizeOfString_ReplacedWithIntPtrSize()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return IntPtr.Size;
                }
            }
            """);
    }

    [Test]
    public async Task UnsafeSizeOfString_WithoutSystemUsing_AddsUsingAndReplacesWithIntPtrSize()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|];
                }
            }
            """,
            """
            using System.Runtime.CompilerServices;
            using System;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return IntPtr.Size;
                }
            }
            """);
    }

    [Test]
    public async Task ClassConstrainedTypeArgument_ReplacedWithIntPtrSize()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize<T>()
                    where T : class
                {
                    return [|Unsafe.SizeOf<T>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize<T>()
                    where T : class
                {
                    return IntPtr.Size;
                }
            }
            """);
    }

    [Test]
    public async Task ShadowedIntPtr_ReplacedWithFullyQualifiedIntPtrSize()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public struct IntPtr
            {
            }

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public struct IntPtr
            {
            }

            public class Program
            {
                public int GetSize()
                {
                    return System.IntPtr.Size;
                }
            }
            """);
    }

    [Test]
    public async Task ShadowedIntPtrAndSystem_UsesGlobalQualifiedFallback()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class System
            {
            }

            public struct IntPtr
            {
            }

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class System
            {
            }

            public struct IntPtr
            {
            }

            public class Program
            {
                public int GetSize()
                {
                    return global::System.IntPtr.Size;
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnsafeSizeOfCalls_ReplacedInOneBatch()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|] + [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return IntPtr.Size + IntPtr.Size;
                }
            }
            """);
    }

    [Test]
    public async Task UnsafeSizeOfString_WithInteropUsing_ReplacedWithMarshalSizeOf()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.MarshalEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Marshal.SizeOf<string>();
                }
            }
            """);
    }

    [Test]
    public async Task UnsafeSizeOfObject_WithoutInteropUsing_AddsUsingAndReplacesWithMarshalSizeOf()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.MarshalEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Marshal.SizeOf<object>();
                }
            }
            """);
    }

    [Test]
    public async Task ShadowedMarshal_UsesQualifiedMarshalFallback()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.MarshalEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Marshal
            {
            }

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Marshal
            {
            }

            public class Program
            {
                public int GetSize()
                {
                    return System.Runtime.InteropServices.Marshal.SizeOf<object>();
                }
            }
            """);
    }

    [Test]
    public async Task ClassConstrainedTypeArgument_ReplacedWithMarshalSizeOf()
    {
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.MarshalEquivalenceKey;

        await TestCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize<T>()
                    where T : class
                {
                    return [|Unsafe.SizeOf<T>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize<T>()
                    where T : class
                {
                    return Marshal.SizeOf<T>();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnsafeSizeOfCalls_ReplacedWithMarshalSizeOfInOneBatch()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.MarshalEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|] + [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Marshal.SizeOf<string>() + Marshal.SizeOf<object>();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnsafeSizeOfCalls_WithoutInteropUsing_AddsUsingOnceInOneBatch()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.MarshalEquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|] + [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System;
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Marshal.SizeOf<string>() + Marshal.SizeOf<object>();
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnsafeSizeOfCalls_WithoutSystemUsing_AddsUsingOnceInOneBatch()
    {
        Test.NumberOfFixAllIterations = 1;
        Test.CodeActionEquivalenceKey = UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey;

        await TestBatchCodeFixAsync(
            """
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return [|Unsafe.SizeOf<string>()|] + [|Unsafe.SizeOf<object>()|];
                }
            }
            """,
            """
            using System.Runtime.CompilerServices;
            using System;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return IntPtr.Size + IntPtr.Size;
                }
            }
            """);
    }

    [Test]
    public async Task BothIntentActions_AreRegisteredWithDistinctKeysAndTitles()
    {
        var (workspace, document) = await RoslynWorkspaceTestHelpers.CreateDocumentAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Unsafe.SizeOf<string>();
                }
            }
            """,
            CancellationToken.None);

        using (workspace)
        {
            var compilation = await document.Project.GetCompilationAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("The test document could not be compiled");

            var diagnostics = (await compilation
                    .WithAnalyzers([new UnsafeSizeOfOnReferenceTypeAnalyzer()])
                    .GetAnalyzerDiagnosticsAsync(CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0041")
                .ToImmutableArray();

            await Assert.That(diagnostics.Length).IsEqualTo(1);

            var actions = new List<CodeAction>();
            var provider = new UnsafeSizeOfOnReferenceTypeCodeFix();

            foreach (var diagnostic in diagnostics)
            {
                var context = new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None);

                await provider.RegisterCodeFixesAsync(context);
            }

            var byKey = actions.ToDictionary(
                static action => action.EquivalenceKey!,
                static action => action.Title);

            await Assert.That(byKey.Count).IsEqualTo(2);
            await Assert.That(byKey[UnsafeSizeOfOnReferenceTypeCodeFix.EquivalenceKey])
                .IsEqualTo(UnsafeSizeOfOnReferenceTypeCodeFix.Title);
            await Assert.That(byKey[UnsafeSizeOfOnReferenceTypeCodeFix.MarshalEquivalenceKey])
                .IsEqualTo(UnsafeSizeOfOnReferenceTypeCodeFix.MarshalTitle);
        }
    }

    [Test]
    public async Task UnconstrainedTypeArgument_RegistersNoCodeAction()
    {
        await AssertRegistersNoCodeActionAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize<T>()
                {
                    return Unsafe.SizeOf<T>();
                }
            }
            """);
    }

    [Test]
    public async Task UnsafeSizeOfInt_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class Program
            {
                public int GetSize()
                {
                    return Unsafe.SizeOf<int>();
                }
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
                    .WithAnalyzers([new UnsafeSizeOfOnReferenceTypeAnalyzer()])
                    .GetAnalyzerDiagnosticsAsync(CancellationToken.None))
                .Where(static diagnostic => diagnostic.Id is "FXL0041")
                .ToImmutableArray();

            await Assert.That(diagnostics.Length).IsEqualTo(1);

            var actions = new List<CodeAction>();
            var provider = new UnsafeSizeOfOnReferenceTypeCodeFix();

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

