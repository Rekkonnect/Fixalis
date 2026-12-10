// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;
using Garyon.Objects;
using Garyon.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Fixalis.Tests.Analyzers;

public abstract class BaseAnalyzerSanityTests
{
    protected static async Task AssertAllAnalyzersWork(
        IDiagnosticAnalyzerGetter diagnosticAnalyzerGetter,
        Func<MultipleAnalyzerWorkspaceTest, Task> testMutation,
        CancellationToken cancellationToken)
    {
        const string analyzerFailedDiagnostic = "AD0001";

        var analyzers = diagnosticAnalyzerGetter.CreateAnalyzers();
        await Assert.That(analyzers).IsNotEmpty();
        var test = MultipleAnalyzerWorkspaceTest.Create(analyzers);
        await testMutation(test);
        var diagnostics = await test.RunAnalyzers(cancellationToken);
        var analyzerFailureDiagnostics = diagnostics
            .Where(s => s.Id is analyzerFailedDiagnostic)
            .ToList();

        if (analyzerFailureDiagnostics is not [])
        {
            Assert.Fail(
                $"""
                Expected no analyzer failures, but some failed:

                {PrettyPrintDiagnostics(analyzerFailureDiagnostics)}
                """);
        }

        static string PrettyPrintDiagnostics(IReadOnlyList<Diagnostic> diagnostics)
        {
            return string.Join("\n", diagnostics.Select(s => $"- {s.GetMessage()}"));
        }
    }

    protected static async Task TestSingleCSharpSource(
        IDiagnosticAnalyzerGetter diagnosticAnalyzerGetter,
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string source,
        CancellationToken cancellationToken)
    {
        await AssertAllAnalyzersWork(
            diagnosticAnalyzerGetter, MutateTest, cancellationToken);

        async Task MutateTest(MultipleAnalyzerWorkspaceTest test)
        {
            var project = test.Workspace.CurrentSolution.Projects.First();
            var documentId = DocumentId.CreateNewId(project.Id);
            var replacedSolution = test.Workspace.CurrentSolution
                .AddDocument(documentId, "test0.cs", source);
            test.Workspace.TryApplyChanges(replacedSolution);

            var documents = test.Workspace.CurrentSolution.Projects
                .SelectMany(s => s.Documents)
                .Select(s => s.Id);
            await Assert.That(documents.Single()).IsEquatableOrEqualTo(documentId);
        }
    }

    protected static async Task TestSingleCSharpSourceFixalis(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string source,
        CancellationToken cancellationToken)
    {
        await TestSingleCSharpSource(
            Singleton<FixalisDiagnosticAnalyzerGetter>.Instance,
            source,
            cancellationToken);
    }

    public interface IDiagnosticAnalyzerGetter
    {
        public ImmutableArray<DiagnosticAnalyzer> CreateAnalyzers();
    }

    public sealed class FixalisDiagnosticAnalyzerGetter : IDiagnosticAnalyzerGetter
    {
        private static readonly Lazy<ImmutableArray<Type>> _fixalisAnalyzerTypes
            = new(GetAllFixalisAnalyzerTypes);

        public ImmutableArray<DiagnosticAnalyzer> CreateAnalyzers()
        {
            var types = _fixalisAnalyzerTypes.Value;
            return types.Select(CreateInstance)
                .ToImmutableArray();

            static DiagnosticAnalyzer CreateInstance(Type type)
            {
                return Activator.CreateInstance(type) as DiagnosticAnalyzer
                    ?? throw new TypeInitializationException(
                        "The given analyzer type could not be instantiated", null);
            }
        }

        private static ImmutableArray<Type> GetAllFixalisAnalyzerTypes()
        {
            return typeof(FixalisDiagnosticAnalyzer).Assembly.GetTypes()
                .Where(s => s.Inherits<CSharpDiagnosticAnalyzer>())
                .Where(s => !s.IsAbstract)
                .ToImmutableArray();
        }
    }
}

