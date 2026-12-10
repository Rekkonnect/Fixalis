// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Diagnostics.Contracts;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ContractElidedInReleaseAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (method is null)
        {
            return;
        }

        if (!IsContractMethod(method))
        {
            return;
        }

        // Contract members are [Conditional("CONTRACTS_FULL")]. When the symbol
        // is defined for the compilation or the file, the call is retained in
        // Release and the diagnostic would be false.
        if (IsContractsFullDefined(context))
        {
            return;
        }

        var location = invocation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0036(location));
    }

    private static bool IsContractsFullDefined(OperationAnalysisContext context)
    {
        const string contractsFullSymbol = "CONTRACTS_FULL";

        if (context.Operation.Syntax.SyntaxTree.Options is CSharpParseOptions parseOptions
            && parseOptions.PreprocessorSymbolNames.Contains(contractsFullSymbol))
        {
            return true;
        }

        var root = context.Operation.Syntax.SyntaxTree.GetRoot(context.CancellationToken);
        return root.GetFirstToken(includeZeroWidth: true).LeadingTrivia
            .Select(static trivia => trivia.GetStructure())
            .OfType<DefineDirectiveTriviaSyntax>()
            .Any(static directive => directive.Name.ValueText == contractsFullSymbol);
    }

    private static bool IsContractMethod(IMethodSymbol method)
    {
        if (method.Name is not ("Assert" or "Assume" or "Ensures" or "Requires" or "ForAll" or "Exists" or "Invariant" or "ContractAttribute"))
        {
            return false;
        }

        var containingType = method.ContainingType;
        return containingType.Name is "Contract" &&
               containingType.ContainingNamespace.HasQualifiedName("System.Diagnostics.Contracts");
    }
}

