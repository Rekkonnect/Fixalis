// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports source types that expose the foreach pattern but do not implement
/// <c>IEnumerable</c>, so LINQ operators are not available. A type must expose
/// a public <c>GetEnumerator</c> and the returned enumerator must have
/// <c>MoveNext</c> and <c>Current</c> before it is considered intentional.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class IncompleteLinqContractAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string EnumerableName = "System.Collections.IEnumerable";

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

        if (type.AllInterfaces.Any(IsEnumerable))
        {
            return;
        }

        var enumerators = type.GetMembers("GetEnumerator")
            .OfType<IMethodSymbol>()
            .Where(static method =>
                !method.IsStatic
                && !method.ReturnsVoid
                && method.Parameters.Length == 0
                && method.DeclaredAccessibility is Accessibility.Public
                    or Accessibility.Internal)
            .ToArray();

        foreach (var getEnumerator in enumerators)
        {
            if (getEnumerator.ReturnType is not INamedTypeSymbol enumerator)
            {
                continue;
            }

            bool hasMoveNext = enumerator.GetMembers("MoveNext")
                .OfType<IMethodSymbol>()
                .Any(static method =>
                    !method.IsStatic
                    && method.Parameters.Length == 0
                    && method.ReturnType.SpecialType == SpecialType.System_Boolean);

            bool hasCurrent = enumerator.GetMembers("Current")
                .OfType<IPropertySymbol>()
                .Any(static property =>
                    !property.IsStatic
                    && property.GetMethod is not null);

            if (!hasMoveNext || !hasCurrent)
            {
                continue;
            }

            Report(context, type);
            return;
        }
    }

    private static bool IsEnumerable(INamedTypeSymbol type)
    {
        return type.ToDisplayString() == EnumerableName
            || type.OriginalDefinition.ToDisplayString()
                == "System.Collections.Generic.IEnumerable<T>";
    }

    private static void Report(SymbolAnalysisContext context, INamedTypeSymbol type)
    {
        var syntax = type.DeclaringSyntaxReferences[0]
            .GetSyntax(context.CancellationToken);
        var location = syntax.GetLocation();

        if (syntax is BaseTypeDeclarationSyntax declaration)
        {
            location = declaration.Identifier.GetLocation();
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0090(location));
    }
}

