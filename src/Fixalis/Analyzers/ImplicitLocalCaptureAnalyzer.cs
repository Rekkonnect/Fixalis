// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;
using System.Globalization;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports a local function that reads a parameter of the enclosing method
/// without taking it as a parameter of its own. The read works, but the
/// dependency on the enclosing scope is invisible at the local function, so the
/// rule is opt-in through .editorconfig.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ImplicitLocalCaptureAnalyzer
    : FixalisDiagnosticAnalyzer
{
    public const string OptionName = "Fixalis_warn_implicit_local_capture";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeMethod,
            SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        if (method.Body is null || !IsEnabled(context))
        {
            return;
        }

        var methodSymbol = context.SemanticModel
            .GetDeclaredSymbol(method, context.CancellationToken);
        if (methodSymbol is null)
        {
            return;
        }

        foreach (var localFunction in LocalFunctionSymbols.GetLocalFunctions(method))
        {
            var reported = new HashSet<IParameterSymbol>(SymbolEqualityComparer.Default);

            foreach (var identifier in localFunction.DescendantNodes().OfType<IdentifierNameSyntax>())
            {
                if (LocalFunctionSymbols.IsInsideNameOf(identifier, localFunction))
                {
                    continue;
                }

                if (context.SemanticModel
                    .GetSymbolInfo(identifier, context.CancellationToken)
                    .Symbol is not IParameterSymbol parameter)
                {
                    continue;
                }

                if (!SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, methodSymbol)
                    || !reported.Add(parameter))
                {
                    continue;
                }

                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0100(
                        identifier.GetLocation(),
                        parameter.Name,
                        localFunction.Identifier.ValueText));
            }
        }
    }

    private static bool IsEnabled(SyntaxNodeAnalysisContext context)
    {
        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider
            .GetOptions(context.Node.SyntaxTree);

        return options.TryGetValue(OptionName, out string? value)
            && bool.TryParse(value, out bool enabled)
            && enabled;
    }
}

