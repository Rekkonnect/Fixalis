// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using System.Dynamic;

namespace Fixalis.Tests.Analyzers;

public sealed class DynamicMemberAccessRuntimeOracleTests
{
    private const string SampleDeclaration = """
        public class Sample
        {
            public int Value { get; set; }

            public string Name => "sample";

            public int Add(int left, int right) => left + right;

            public void Generic<T>(T value)
                where T : struct
            {
            }
        }
        """;

    private static readonly DynamicScenario[] Scenarios =
    [
        new(
            "ExistingMethod",
            WrapInRun("dynamic value = new Sample(); value.Add(1, 2);"),
            RunExistingMethod,
            IsPredictable: true,
            Reason: "exact receiver type from new Sample()"),
        new(
            "MissingMethod",
            WrapInRun("dynamic value = new Sample(); value.Missing();"),
            RunMissingMethod,
            IsPredictable: true,
            Reason: "member name absent from the exact receiver type"),
        new(
            "WrongArity",
            WrapInRun("dynamic value = new Sample(); value.Add(1);"),
            RunWrongArity,
            IsPredictable: true,
            Reason: "no overload accepts the supplied argument count"),
        new(
            "WrongArgumentType",
            WrapInRun("""dynamic value = new Sample(); value.Add("left", "right");"""),
            RunWrongArgumentType,
            IsPredictable: true,
            Reason: "no overload accepts the supplied argument types"),
        new(
            "ExistingProperty",
            WrapInRun("dynamic value = new Sample(); _ = value.Value;"),
            RunExistingProperty,
            IsPredictable: true,
            Reason: "public getter exists on the exact receiver type"),
        new(
            "MissingProperty",
            WrapInRun("dynamic value = new Sample(); _ = value.Missing;"),
            RunMissingProperty,
            IsPredictable: true,
            Reason: "property name absent from the exact receiver type"),
        new(
            "ReadOnlyPropertyAssignment",
            WrapInRun("""dynamic value = new Sample(); value.Name = "changed";"""),
            RunReadOnlyPropertyAssignment,
            IsPredictable: true,
            Reason: "property exists but has no setter"),
        new(
            "WritablePropertyAssignment",
            WrapInRun("dynamic value = new Sample(); value.Value = 3;"),
            RunWritablePropertyAssignment,
            IsPredictable: true,
            Reason: "property setter exists"),
        new(
            "InheritedObjectMethod",
            WrapInRun("dynamic value = new Sample(); value.ToString();"),
            RunInheritedObjectMethod,
            IsPredictable: true,
            Reason: "member is inherited from System.Object"),
        new(
            "SealedStringMissingMember",
            """
            namespace Example;

            public class Program
            {
                public void Run()
                {
                    dynamic value = "text";
                    value.Missing();
                }
            }
            """,
            RunSealedStringMissingMember,
            IsPredictable: true,
            Reason: "string is sealed, so its member set is exact"),
        new(
            "MultipleMissingMembers",
            WrapInRun("dynamic value = new Sample(); value.Missing(); _ = value.OtherMissing;"),
            RunMultipleMissingMembers,
            IsPredictable: true,
            Reason: "two independent member failures"),
        new(
            "UnknownParameter",
            """
            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    value.Missing();
                }
            }
            """,
            RunUnknownParameter,
            IsPredictable: true,
            Reason: "unknown receiver outside try gets a conservative warning"),
        new(
            "UnknownParameterInsideTry",
            """
            namespace Example;

            public class Program
            {
                public void Run(dynamic value)
                {
                    try
                    {
                        value.Missing();
                    }
                    catch
                    {
                    }
                }
            }
            """,
            RunUnknownParameterInsideTry,
            IsPredictable: true,
            Reason: "unknown receiver inside try is intentionally silent"),
        new(
            "ReassignedLocal",
            """
            namespace Example;

            public class Sample
            {
            }

            public class Other
            {
            }

            public class Program
            {
                public void Run()
                {
                    dynamic value = new Sample();
                    value = new Other();
                    value.Missing();
                }
            }
            """,
            RunReassignedLocal,
            IsPredictable: true,
            Reason: "unconditional reassignment updates the exact type"),
        new(
            "ConditionallyReassignedLocal",
            """
            namespace Example;

            public class Sample
            {
            }

            public class Other
            {
            }

            public class Program
            {
                public void Run(bool condition)
                {
                    dynamic value = new Sample();
                    if (condition)
                    {
                        value = new Other();
                    }

                    value.Missing();
                }
            }
            """,
            RunConditionallyReassignedLocal,
            IsPredictable: true,
            Reason: "conditional reassignment abandons exact-type tracking and falls back to a conservative warning"),
        new(
            "ExpandoObjectSetAndGet",
            """
            using System.Dynamic;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    dynamic value = new ExpandoObject();
                    value.Anything = 1;
                    _ = value.Anything;
                }
            }
            """,
            RunExpandoObjectSetAndGet,
            IsPredictable: false,
            Reason: "ExpandoObject implements IDynamicMetaObjectProvider"),
        new(
            "ExpandoObjectMissingGet",
            """
            using System.Dynamic;

            namespace Example;

            public class Program
            {
                public void Run()
                {
                    dynamic value = new ExpandoObject();
                    _ = value.Missing;
                }
            }
            """,
            RunExpandoObjectMissingGet,
            IsPredictable: false,
            Reason: "IDynamicMetaObjectProvider members are resolved by the DLR"),
        new(
            "ReturnTypeMismatch",
            WrapInRun("dynamic value = new Sample(); string text = value.Add(1, 2);"),
            RunReturnTypeMismatch,
            IsPredictable: true,
            Reason: "the only compatible overload returns int, which is not implicitly convertible to the declared string target"),
        new(
            "DynamicIndexer",
            WrapInRun("dynamic value = new Sample(); _ = value[0];"),
            RunDynamicIndexer,
            IsPredictable: false,
            Reason: "indexer binding is a separate operation kind"),
        new(
            "GenericConstraint",
            WrapInRun("""dynamic value = new Sample(); value.Generic<string>("text");"""),
            RunGenericConstraint,
            IsPredictable: true,
            Reason: "the generic parameter type is incompatible with the supplied argument"),
    ];

    [Test]
    public async Task PredictableScenarios_MatchRuntimeOutcome()
    {
        var mismatches = new List<string>();

        foreach (var scenario in Scenarios.Where(static s => s.IsPredictable))
        {
            var runtime = scenario.Run();
            var diagnostics = await AnalyzeAsync(scenario.Source);
            bool reported = diagnostics.Length > 0;

            if (reported == runtime.Succeeded)
            {
                mismatches.Add(
                    $"{scenario.Name}: runtime {(runtime.Succeeded ? "succeeded" : "failed")} "
                    + $"but analyzer {(reported ? "reported" : "stayed silent")} ({runtime.FailureType})");
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task UnpredictableScenarios_AreSilentAndRecorded()
    {
        var unpredictable = Scenarios.Where(static s => !s.IsPredictable).ToList();
        var lines = new List<string>();

        foreach (var scenario in unpredictable)
        {
            var runtime = scenario.Run();
            var diagnostics = await AnalyzeAsync(scenario.Source);

            await Assert.That(diagnostics)
                .IsEmpty()
                .Because($"{scenario.Name} is outside the current prediction scope: {scenario.Reason}");

            lines.Add(
                $"| {scenario.Name} | {(runtime.Succeeded ? "success" : $"fail: {runtime.FailureType}")} | silent | {scenario.Reason} |");
        }

        await Assert.That(lines.Count).IsEqualTo(unpredictable.Count);
        await WriteOracleReportAsync();
    }

    [Test]
    public async Task OracleReport_CoversEveryScenario()
    {
        var report = BuildReport();

        foreach (var scenario in Scenarios)
        {
            await Assert.That(report.Contains(scenario.Name, StringComparison.Ordinal)).IsTrue();
        }
    }

    private static string BuildReport()
    {
        var lines = new List<string>
        {
            "# Dynamic member access runtime oracle",
            "",
            "Generated by `DynamicMemberAccessRuntimeOracleTests`.",
            "",
            "| Scenario | Prediction | Runtime | Reason |",
            "| --- | --- | --- | --- |",
        };

        foreach (var scenario in Scenarios)
        {
            var runtime = scenario.Run();
            lines.Add(
                $"| {scenario.Name} | {(scenario.IsPredictable ? "predicted" : "missed")} | "
                + $"{(runtime.Succeeded ? "success" : $"fail: {runtime.FailureType}")} | {scenario.Reason} |");
        }

        return string.Join("\n", lines);
    }

    private static async Task WriteOracleReportAsync()
    {
        string root = LocateRepositoryRoot();
        string outputDirectory = Path.Combine(root, "artifacts", "verification");
        Directory.CreateDirectory(outputDirectory);

        var predicted = Scenarios.Where(static scenario => scenario.IsPredictable).ToList();
        var missed = Scenarios.Where(static scenario => !scenario.IsPredictable).ToList();

        var report = new List<string>
        {
            "# Dynamic member access runtime oracle",
            "",
            "Generated by `DynamicMemberAccessRuntimeOracleTests`.",
            "",
            $"Predicted scenarios: **{predicted.Count}**. Missed by design: **{missed.Count}**.",
            "",
            "## Predicted",
            "",
            "| Scenario | Runtime | Analyzer | Reason |",
            "| --- | --- | --- | --- |",
        };

        foreach (var scenario in predicted)
        {
            var runtime = scenario.Run();
            var diagnostics = await AnalyzeAsync(scenario.Source);
            report.Add(
                $"| {scenario.Name} | {(runtime.Succeeded ? "success" : $"fail: {runtime.FailureType}")} | "
                + $"{(diagnostics.Length > 0 ? "reported" : "silent")} | {scenario.Reason} |");
        }

        report.Add("");
        report.Add("## Missed by design");
        report.Add("");
        report.Add("| Scenario | Runtime | Analyzer | Reason |");
        report.Add("| --- | --- | --- | --- |");

        foreach (var scenario in missed)
        {
            var runtime = scenario.Run();
            report.Add(
                $"| {scenario.Name} | {(runtime.Succeeded ? "success" : $"fail: {runtime.FailureType}")} | "
                + $"silent | {scenario.Reason} |");
        }

        File.WriteAllText(
            Path.Combine(outputDirectory, "dynamic-member-access-oracle.md"),
            string.Join("\n", report));
    }

    private static string LocateRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Fixalis.sln")))
            {
                return directory.FullName;
            }
            directory = directory.Parent;
        }

        return AppContext.BaseDirectory;
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(
            source,
            new CSharpParseOptions(LanguageVersion.Latest));
        var references = CompilationReferences.Runnable
            .Append(MetadataReference.CreateFromFile(typeof(ExpandoObject).Assembly.Location))
            .Append(MetadataReference.CreateFromFile(
                typeof(Microsoft.CSharp.RuntimeBinder.Binder).Assembly.Location))
            .GroupBy(static reference => reference.Display, StringComparer.Ordinal)
            .Select(static group => group.First());

        var compilation = CSharpCompilation.Create(
            "DynamicMemberAccessOracle",
            [tree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var diagnostics = await compilation
            .WithAnalyzers([new DynamicMemberAccessWillFailAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return diagnostics
            .Where(static diagnostic => diagnostic.Id is "FXL0029" or "FXL0121")
            .ToImmutableArray();
    }

    private static string WrapInRun(string body)
    {
        return $$"""
            namespace Example;

            {{SampleDeclaration}}

            public class Program
            {
                public void Run()
                {
                    {{body}}
                }
            }
            """;
    }

    private static RuntimeOutcome Execute(Func<object?> action)
    {
        try
        {
            action();
            return new(true, null);
        }
        catch (Exception exception)
        {
            return new(false, exception.GetType().Name);
        }
    }

    private static RuntimeOutcome RunExistingMethod()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Add(1, 2);
            return null;
        });

    private static RuntimeOutcome RunMissingMethod()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Missing();
            return null;
        });

    private static RuntimeOutcome RunWrongArity()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Add(1);
            return null;
        });

    private static RuntimeOutcome RunWrongArgumentType()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Add("left", "right");
            return null;
        });

    private static RuntimeOutcome RunExistingProperty()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            _ = value.Value;
            return null;
        });

    private static RuntimeOutcome RunMissingProperty()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            _ = value.Missing;
            return null;
        });

    private static RuntimeOutcome RunReadOnlyPropertyAssignment()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Name = "changed";
            return null;
        });

    private static RuntimeOutcome RunWritablePropertyAssignment()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Value = 3;
            return null;
        });

    private static RuntimeOutcome RunInheritedObjectMethod()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.ToString();
            return null;
        });

    private static RuntimeOutcome RunSealedStringMissingMember()
        => Execute(static () =>
        {
            dynamic value = "text";
            value.Missing();
            return null;
        });

    private static RuntimeOutcome RunMultipleMissingMembers()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Missing();
            _ = value.OtherMissing;
            return null;
        });

    private static RuntimeOutcome RunUnknownParameter()
        => Execute(() =>
        {
            dynamic value = new Sample();
            UnknownParameterConsumer(value);
            return null;
        });

    private static void UnknownParameterConsumer(dynamic value)
    {
        value.Missing();
    }

    private static RuntimeOutcome RunUnknownParameterInsideTry()
        => Execute(() =>
        {
            dynamic value = new Sample();
            try
            {
                UnknownParameterConsumer(value);
            }
            catch
            {
            }
            return null;
        });

    private static RuntimeOutcome RunReassignedLocal()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value = new Other();
            value.Missing();
            return null;
        });

    private static RuntimeOutcome RunConditionallyReassignedLocal()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            if (DateTime.UtcNow.Ticks < 0)
            {
                value = new Other();
            }
            value.Missing();
            return null;
        });

    private static RuntimeOutcome RunExpandoObjectSetAndGet()
        => Execute(static () =>
        {
            dynamic value = new ExpandoObject();
            value.Anything = 1;
            _ = value.Anything;
            return null;
        });

    private static RuntimeOutcome RunExpandoObjectMissingGet()
        => Execute(static () =>
        {
            dynamic value = new ExpandoObject();
            _ = value.Missing;
            return null;
        });

    private static RuntimeOutcome RunReturnTypeMismatch()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            string text = value.Add(1, 2);
            return text;
        });

    private static RuntimeOutcome RunDynamicIndexer()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            _ = value[0];
            return null;
        });

    private static RuntimeOutcome RunGenericConstraint()
        => Execute(static () =>
        {
            dynamic value = new Sample();
            value.Generic<string>("text");
            return null;
        });

    private sealed class Sample
    {
        public int Value { get; set; }

        public string Name => "sample";

        public int Add(int left, int right) => left + right;

        public void Generic<T>(T value)
            where T : struct
        {
        }
    }

    private sealed class Other
    {
    }

    private sealed record DynamicScenario(
        string Name,
        string Source,
        Func<RuntimeOutcome> Run,
        bool IsPredictable,
        string Reason);

    private sealed record RuntimeOutcome(bool Succeeded, string? FailureType);
}

