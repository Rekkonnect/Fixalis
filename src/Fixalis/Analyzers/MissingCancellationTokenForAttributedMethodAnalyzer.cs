// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MissingCancellationTokenForAttributedMethodAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string CancellationTokenMetadataName = "System.Threading.CancellationToken";
    private const string TestAttributeName = "NUnit.Framework.TestAttribute";
    private const string TestFixtureAttributeName = "NUnit.Framework.TestFixtureAttribute";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeMethod,
            SymbolKind.Method);
    }

    private void AnalyzeMethod(SymbolAnalysisContext context)
    {
        var method = (IMethodSymbol)context.Symbol;

        if (method.Parameters.Any(p =>
            p.Type.ToDisplayString() == CancellationTokenMetadataName))
        {
            return;
        }

        foreach (var attribute in method.GetAttributes())
        {
            var attributeClass = attribute.AttributeClass;
            if (attributeClass is null)
            {
                continue;
            }

            var attributeName = attributeClass.ToDisplayString();

            if (attributeName is TestAttributeName or TestFixtureAttributeName)
            {
                var location = method.Locations.FirstOrDefault();
                if (location is not null)
                {
                    ReportDiagnostic(context,
                        DiagnosticsFactory.CreateFXL0044(location, attributeClass.Name));
                }
                break;
            }
        }
    }
}

