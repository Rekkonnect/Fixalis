// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports source types that declare a <c>GetAwaiter</c> method whose returned
/// awaiter does not satisfy the awaitable pattern. The type must declare at
/// least two awaitable-shape elements before it is considered intentional.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class IncompleteAwaitableContractAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string NotifyCompletionName
        = "System.Runtime.CompilerServices.INotifyCompletion";
    private const string CriticalNotifyCompletionName
        = "System.Runtime.CompilerServices.ICriticalNotifyCompletion";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeType,
            SymbolKind.NamedType);
    }

    private void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.DeclaringSyntaxReferences.Length == 0)
        {
            return;
        }

        var awaiters = type.GetMembers("GetAwaiter")
            .OfType<IMethodSymbol>()
            .Where(static method =>
                !method.IsStatic
                && !method.ReturnsVoid
                && method.Parameters.Length == 0
                && method.DeclaredAccessibility is Accessibility.Public
                    or Accessibility.Internal)
            .ToArray();

        if (awaiters.Length == 0)
        {
            return;
        }

        foreach (var getAwaiter in awaiters)
        {
            if (getAwaiter.ReturnType is not INamedTypeSymbol awaiter)
            {
                Report(context, type);
                return;
            }

            bool hasIsCompleted = awaiter.GetMembers("IsCompleted")
                .OfType<IPropertySymbol>()
                .Any(static property =>
                    !property.IsStatic
                    && property.Type.SpecialType == SpecialType.System_Boolean
                    && property.GetMethod is not null);

            bool hasGetResult = awaiter.GetMembers("GetResult")
                .OfType<IMethodSymbol>()
                .Any(static method =>
                    !method.IsStatic
                    && method.Parameters.Length == 0);

            bool implementsNotifyCompletion = awaiter.AllInterfaces.Any(
                static implemented =>
                    implemented.ToDisplayString() is
                        NotifyCompletionName or CriticalNotifyCompletionName);

            if (!hasIsCompleted || !hasGetResult || !implementsNotifyCompletion)
            {
                Report(context, type);
                return;
            }
        }
    }

    private static void Report(SymbolAnalysisContext context, INamedTypeSymbol type)
    {
        var location = type.DeclaringSyntaxReferences[0]
            .GetSyntax(context.CancellationToken)
            .GetLocation();

        if (type.DeclaringSyntaxReferences[0]
            .GetSyntax(context.CancellationToken) is BaseTypeDeclarationSyntax declaration)
        {
            location = declaration.Identifier.GetLocation();
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0089(location));
    }
}

