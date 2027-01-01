// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.CodeFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace Fixalis.Tests.CodeFixes;

[NotInParallel]
[InheritsTests]
public sealed class MakeDynamicAccessSafeCodeFixTests
    : BaseCodeFixTests<DynamicMemberAccessWillFailAnalyzer, MakeDynamicAccessSafeCodeFix>
{
    [Test]
    public async Task UseConcreteType_ReplacesDynamicDeclaration()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.Missing|}();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    value.Missing();
                }
            }
            """);
    }

    [Test]
    public async Task GuardWithTryCatch_WrapsBlindAccess()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    {|FXL0029:value.Missing|}();
                }
            }
            """,
            """
            using System;
            using Microsoft.CSharp.RuntimeBinder;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.Missing();
                    }
                    catch (RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GuardWithTryCatch_WithExistingUsing_DoesNotDuplicateUsing()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;
            using Microsoft.CSharp.RuntimeBinder;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    {|FXL0029:value.Missing|}();
                }
            }
            """,
            """
            using System;
            using Microsoft.CSharp.RuntimeBinder;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.Missing();
                    }
                    catch (RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GuardWithTryCatch_ShadowedRuntimeBinderException_UsesQualifiedFallback()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class RuntimeBinderException
            {
            }

            public class Program
            {
                public void Run(dynamic value)
                {
                    {|FXL0029:value.Missing|}();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class RuntimeBinderException
            {
            }

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.Missing();
                    }
                    catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task GuardWithTryCatch_UnavailableRuntimeBinderException_UsesQualifiedFallback()
    {
        using var workspace = new AdhocWorkspace();
        var projectId = ProjectId.CreateNewId();
        workspace.AddProject(ProjectInfo.Create(
            projectId,
            VersionStamp.Create(),
            "Test",
            "Test",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));
        var document = workspace.AddDocument(
            projectId,
            "Test.cs",
            SourceText.From(
                """
                namespace Example;

                public class Program
                {
                    public void Run(dynamic value)
                    {
                        value.Missing();
                    }
                }
                """));
        var documentId = document.Id;
        var root = await document.GetSyntaxRootAsync();
        var memberAccess = root!
            .DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Single();
        var diagnostic = Diagnostic.Create(
            new DiagnosticDescriptor(
                "FXL0029",
                "Dynamic member access will fail",
                "Dynamic member access will fail",
                "Validity",
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true),
            Location.Create(root.SyntaxTree, memberAccess.Span));

        var actions = new List<CodeAction>();
        await new MakeDynamicAccessSafeCodeFix().RegisterCodeFixesAsync(
            new CodeFixContext(
                document,
                diagnostic,
                (action, _) => actions.Add(action),
                CancellationToken.None));

        var guard = actions.Single(action => action.EquivalenceKey == "GuardWithTryCatch");
        var operations = await guard.GetOperationsAsync(CancellationToken.None);
        var apply = operations.OfType<ApplyChangesOperation>().Single();
        var changed = apply.ChangedSolution.GetDocument(documentId)!;
        string text = (await changed.GetTextAsync()).ToString();

        await Assert.That(text).Contains(
            "catch (global::Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)");
        await Assert.That(text).DoesNotContain("using Microsoft.CSharp.RuntimeBinder;");
    }

    [Test]
    public async Task UseConcreteType_UnimportedType_AddsUsingAndUsesSimpleName()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            namespace Other
            {
                public class Sample
                {
                }
            }

            namespace Example
            {
                public class Program
                {
                    public void Run()
                    {
                        dynamic value = Factory.Create();
                        {|FXL0029:value.Missing|}();
                    }
                }

                public static class Factory
                {
                    public static Other.Sample Create() => new Other.Sample();
                }
            }
            """,
            """
            using Other;

            namespace Other
            {
                public class Sample
                {
                }
            }

            namespace Example
            {
                public class Program
                {
                    public void Run()
                    {
                        Sample value = Factory.Create();
                        value.Missing();
                    }
                }

                public static class Factory
                {
                    public static Other.Sample Create() => new Other.Sample();
                }
            }
            """);
    }

    [Test]
    public async Task ConcreteTypeFix_AffectsAllUsages()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    {|FXL0029:value.Missing|}();
                    {|FXL0029:value.OtherMissing|}();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    value.Missing();
                    value.OtherMissing();
                }
            }
            """);
    }

    [Test]
    public async Task BatchGuardWithTryCatch()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestBatchCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    {|FXL0029:value.First|}();
                    {|FXL0029:value.Second|}();
                }
            }
            """,
            """
            using System;
            using Microsoft.CSharp.RuntimeBinder;

            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.First();
                    }
                    catch (RuntimeBinderException)
                    {
                    }
                    try
                    {
                        value.Second();
                    }
                    catch (RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NoConcreteTypeFix_ForDynamicInitializer()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value = GetDynamic();
                    {|FXL0029:value.Missing|}();
                }
            }
            """,
            """
            using System;
            using Microsoft.CSharp.RuntimeBinder;

            namespace Example;

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value = GetDynamic();
                    try
                    {
                        value.Missing();
                    }
                    catch (RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ConditionalAccess_ConcreteTypeFix()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value?{|FXL0029:.Missing|}();
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    value?.Missing();
                }
            }
            """);
    }

    [Test]
    public async Task KnownFailureInsideTry_OnlyConcreteTypeFix()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    try
                    {
                        {|FXL0029:value.Missing|}();
                    }
                    catch
                    {
                    }
                }
            }
            """,
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    try
                    {
                        value.Missing();
                    }
                    catch
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task DynamicLocalWithoutInitializer_GuardFix()
    {
        Test.CodeActionEquivalenceKey = "GuardWithTryCatch";

        await TestCodeFixAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value;
                    value = GetDynamic();
                    {|FXL0029:value.Missing|}();
                }
            }
            """,
            """
            using System;
            using Microsoft.CSharp.RuntimeBinder;

            namespace Example;

            public class Sample
            {
            }

            public class Program
            {
                public dynamic GetDynamic() => null!;

                public void Run()
                {
                    dynamic value;
                    value = GetDynamic();
                    try
                    {
                        value.Missing();
                    }
                    catch (RuntimeBinderException)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NoDiagnostic_NoCodeFix()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Sample
            {
                public int Add(int left, int right) => left + right;
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value.Add(1, 2);
                }
            }
            """);
    }

    [Test]
    public async Task ReturnTypeMismatch_OffersConcreteTypeFix()
    {
        Test.CompilerDiagnostics = CompilerDiagnostics.None;
        Test.CodeActionEquivalenceKey = "UseConcreteType";

        await TestCodeFixAsync(
            """
            namespace Example;

            public class Sample
            {
                public int Add(int left, int right) => left + right;
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    string text = {|FXL0121:value.Add(1, 2)|};
                }
            }
            """,
            """
            namespace Example;

            public class Sample
            {
                public int Add(int left, int right) => left + right;
            }

            public class Program
            {
                public void Run()
                {
                    Sample value = new Sample();
                    string text = value.Add(1, 2);
                }
            }
            """);
    }
}

