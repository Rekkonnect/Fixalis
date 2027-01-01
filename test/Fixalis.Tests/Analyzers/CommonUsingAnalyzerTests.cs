// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CommonUsingAnalyzerTests
    : BaseDiagnosticTests<CommonUsingAnalyzer>
{
    // An analyzer config document needs an absolute path, and the documents must
    // live under it for Roslyn to match a section, so the fixtures are rooted.
    private const string ProjectRoot = "/CommonUsingProject";

    private const string AbsoluteAndRelativeEditorConfig = """
        root = true

        [*.cs]
        Fixalis_common_using_absolute_threshold = 2
        Fixalis_common_using_relative_threshold = 50
        """;

    private const string RelativeOnlyEditorConfig = """
        root = true

        [*.cs]
        Fixalis_common_using_relative_threshold = 50
        """;

    [Test]
    public async Task ThreeFiles_AboveAbsoluteAndRelative_ReportsOnce()
    {
        UseEditorConfig(AbsoluteAndRelativeEditorConfig);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStringBuilder("[|using System.Text;|]", "Alpha")),
                Source("Beta.cs", UsingStringBuilder("using System.Text;", "Beta")),
                Source("Gamma.cs", UsingStringBuilder("using System.Text;", "Gamma")),
            ]);
    }

    [Test]
    public async Task ThreeFiles_BelowBothThresholds_NoDiagnostics()
    {
        UseEditorConfig("""
            root = true

            [*.cs]
            Fixalis_common_using_absolute_threshold = 5
            Fixalis_common_using_relative_threshold = 80
            """);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStringBuilder("using System.Text;", "Alpha")),
                Source("Beta.cs", UsingStringBuilder("using System.Text;", "Beta")),
                Source("Gamma.cs", PlainType("Gamma")),
            ]);
    }

    [Test]
    public async Task EditorConfigOverride_IsHonoured()
    {
        // Two of three files is 66%, below the 70% default, so the report can
        // only come from the configured 50%.
        UseEditorConfig(RelativeOnlyEditorConfig);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStringBuilder("[|using System.Text;|]", "Alpha")),
                Source("Beta.cs", UsingStringBuilder("using System.Text;", "Beta")),
                Source("Gamma.cs", PlainType("Gamma")),
            ]);
    }

    [Test]
    public async Task SingleFileProject_RelativeRuleNeverReports()
    {
        await TestCodeAsync(
            [Source("Alpha.cs", UsingStringBuilder("using System.Text;", "Alpha"))]);
    }

    [Test]
    public async Task NamespaceAlreadyGlobal_NoDiagnostics()
    {
        UseEditorConfig(AbsoluteAndRelativeEditorConfig);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStringBuilder("using System.Text;", "Alpha")),
                Source("Beta.cs", UsingStringBuilder("using System.Text;", "Beta")),
                Source("_GlobalUsings.cs", "global using System.Text;"),
            ]);
    }

    [Test]
    public async Task StaticUsing_NoDiagnostics()
    {
        UseEditorConfig(AbsoluteAndRelativeEditorConfig);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStaticMath("Alpha")),
                Source("Beta.cs", UsingStaticMath("Beta")),
            ]);
    }

    [Test]
    public async Task CommonUsing_IsNotACompilerDiagnostic()
    {
        // The policy needs proof that the toolchain reports nothing for this
        // shape. CompilerDiagnostics.Warnings fails the test on any compiler
        // warning or error in the fixture.
        Test.CompilerDiagnostics = CompilerDiagnostics.Warnings;
        UseEditorConfig(AbsoluteAndRelativeEditorConfig);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStringBuilder("[|using System.Text;|]", "Alpha")),
                Source("Beta.cs", UsingStringBuilder("using System.Text;", "Beta")),
                Source("Gamma.cs", UsingStringBuilder("using System.Text;", "Gamma")),
            ]);
    }

    [Test]
    public async Task TwoNamespacesAboveThreshold_ReportOnceEach()
    {
        UseEditorConfig(AbsoluteAndRelativeEditorConfig);

        await TestCodeAsync(
            [
                Source("Alpha.cs", TwoUsings("[|using System.Net;|]\n[|using System.Text;|]", "Alpha")),
                Source("Beta.cs", TwoUsings("using System.Net;\nusing System.Text;", "Beta")),
            ]);
    }

    [Test]
    public async Task GeneratedFiles_AreIgnored()
    {
        UseEditorConfig(AbsoluteAndRelativeEditorConfig);

        await TestCodeAsync(
            [
                Source("Alpha.g.cs", UsingStringBuilder("using System.Text;", "Alpha")),
                Source("Beta.g.cs", UsingStringBuilder("using System.Text;", "Beta")),
            ]);
    }

    [Test]
    public async Task DuplicateUsingInOneFile_CountsFileOnce_NoDiagnostic()
    {
        UseEditorConfig("""
            root = true

            [*.cs]
            Fixalis_common_using_absolute_threshold = 2
            Fixalis_common_using_relative_threshold = 80
            """);

        await TestCodeAsync(
            [
                Source("Alpha.cs", DuplicateUsing("Alpha")),
                Source("Beta.cs", PlainType("Beta")),
            ]);
    }

    [Test]
    public async Task ConfiguredZeroRelativeThreshold_ReportsSharedUsing()
    {
        UseEditorConfig("""
            root = true

            [*.cs]
            Fixalis_common_using_relative_threshold = 0
            """);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStringBuilder("[|using System.Text;|]", "Alpha")),
                Source("Beta.cs", UsingStringBuilder("using System.Text;", "Beta")),
            ]);
    }

    [Test]
    public async Task ConfiguredRelativeThresholdAboveOneHundred_FallsBackToDefault()
    {
        // 150 is neither a share in [0, 1] nor a percentage; the 2-of-3
        // share stays below the 0.70 default and reports nothing.
        UseEditorConfig("""
            root = true

            [*.cs]
            Fixalis_common_using_relative_threshold = 150
            """);

        await TestCodeAsync(
            [
                Source("Alpha.cs", UsingStringBuilder("using System.Text;", "Alpha")),
                Source("Beta.cs", UsingStringBuilder("using System.Text;", "Beta")),
                Source("Gamma.cs", PlainType("Gamma")),
            ]);
    }

    private static TestSourceFile Source(string fileName, string source)
    {
        return new TestSourceFile($"{ProjectRoot}/{fileName}", source);
    }

    private void UseEditorConfig(string content)
    {
        Test.TestState.AnalyzerConfigFiles.Add(("/.editorconfig", content));
    }

    private static string UsingStringBuilder(string usingDirective, string typeName)
    {
        return $$"""
            {{usingDirective}}

            namespace Example;

            internal class {{typeName}}
            {
                public StringBuilder Create() => new();
            }
            """;
    }

    private static string UsingStaticMath(string typeName)
    {
        return $$"""
            using static System.Math;

            namespace Example;

            internal class {{typeName}}
            {
                public double Root(double value) => Sqrt(value);
            }
            """;
    }

    private static string TwoUsings(string usings, string typeName)
    {
        return $$"""
            {{usings}}

            namespace Example;

            internal class {{typeName}}
            {
                public StringBuilder Create() => new();
            }
            """;
    }

    private static string PlainType(string typeName)
    {
        return $$"""
            namespace Example;

            internal class {{typeName}}
            {
            }
            """;
    }

    private static string DuplicateUsing(string typeName)
    {
        return $$"""
            #pragma warning disable CS0105
            using System.Text;
            using System.Text;

            namespace Example;

            internal class {{typeName}}
            {
                public StringBuilder Create() => new();
            }
            """;
    }
}

