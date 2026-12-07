// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Utilities;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;
using System.Collections.Immutable;
using System.Resources;

namespace Fixalis.Tests.Analyzers.DiagnosticReporting;

public sealed class FxltDiagnosticDescriptorStorage : DiagnosticDescriptorStorageBase
{
    protected override string BaseRuleDocsURI => "https://fixalis.io/fixalis/rules/test-internal/hello-world";
    protected override string DiagnosticIDPrefix => "FXLT";
    protected override ResourceManager ResourceManager
        => Singleton<TestDiagnosticsResourceManager>.Instance;

    private const string _testCategory = "Test";

    #region Rules
    public FxltDiagnosticDescriptorStorage()
    {
        using (UseDefaultAnalyzer<EveryInvocationAnalyzer>())
        {
            CreateDiagnosticDescriptor(0010, _testCategory, DiagnosticSeverity.Error);
        }
    }
    #endregion

    private NoOpDisposableBlock UseDefaultAnalyzer<T>()
        where T : DiagnosticAnalyzer
    {
        SetDefaultDiagnosticAnalyzer<T>();
        return new();
    }

    private sealed class TestDiagnosticsResourceManager : ResourceManager
    {
        private static readonly Dictionary<string, string> _resources = CreateResources();

        public override string? GetString(string name)
        {
            return _resources.GetValueOrDefault(name);
        }

        private static Dictionary<string, string> CreateResources()
        {
            var dictionary = new Dictionary<string, string>();
            return dictionary;
        }

        private static IEnumerable<DiagnosticResources> CreateDiagnostics()
        {
            yield return new(
                Id: "FXLT0010",
                Title: "All invocations suck",
                MessageFormat: "This diagnostic proves, once and for all, that all invocations are bad",
                Description: null);
        }

        private static void AddDiagnosticResource(
            Dictionary<string, string> dictionary,
            DiagnosticResources resources)
        {
            dictionary[$"{resources.Id}_Title"] = resources.Title;
            dictionary[$"{resources.Id}_MessageFormat"] = resources.MessageFormat;
            if (resources.Description is not null)
            {
                dictionary[$"{resources.Id}_Description"] = resources.Description;
            }
        }

        private sealed record DiagnosticResources(
            string Id,
            string Title,
            string MessageFormat,
            string? Description);
    }
}

