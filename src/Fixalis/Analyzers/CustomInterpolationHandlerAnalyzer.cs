// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Linq;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports custom interpolated string handler types that do not expose the
/// shape the compiler requires at an interpolation call site. Each missing
/// member is a separate focused rule: <c>FXL0075</c> for the constructor,
/// <c>FXL0114</c> for <c>AppendLiteral(string)</c> and <c>FXL0115</c> for
/// <c>AppendFormatted</c>.
/// <para>
/// The contract is intentionally limited to the shape the compiler looks up:
/// </para>
/// <list type="bullet">
/// <item>a constructor with exactly two <see cref="int"/> parameters,</item>
/// <item>an instance <c>AppendLiteral(string)</c> method,</item>
/// <item>at least one instance <c>AppendFormatted</c> method.</item>
/// </list>
/// <para>
/// Parameter names and method return types are not checked. The compiler
/// accepts any names for the constructor parameters (including
/// <c>int a, int b</c>) and accepts both <c>void</c> and <c>bool</c> returns
/// from the append methods, so requiring more than the shape above would
/// report code that builds successfully.
/// </para>
/// <para>
/// Accessibility is also not checked: a handler constructor that is
/// <c>internal</c> is valid when the handler is used from the same assembly,
/// and the analyzer cannot know every call site.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class CustomInterpolationHandlerAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string InterpolatedStringHandlerAttributeName =
        "System.Runtime.CompilerServices.InterpolatedStringHandlerAttribute";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    private void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        // The action is registered for SymbolKind.NamedType, so the cast is
        // total. The attribute can only be applied to classes and structs.
        var type = (INamedTypeSymbol)context.Symbol;

        if (!HasInterpolatedStringHandlerAttribute(type))
        {
            return;
        }

        var location = type.Locations.FirstOrDefault(static location => location.IsInSource);
        if (location is not null)
        {
            string handlerName = type.Name;

            if (!HasRequiredConstructor(type))
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0075(location, handlerName));
            }

            if (!HasAppendLiteral(type))
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0114(location, handlerName));
            }

            if (!HasAppendFormatted(type))
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0115(location, handlerName));
            }
        }
    }

    private static bool HasInterpolatedStringHandlerAttribute(INamedTypeSymbol type)
    {
        return type.GetAttributes().Any(
            static attribute => attribute.AttributeClass?.ToDisplayString()
                == InterpolatedStringHandlerAttributeName);
    }

    private static bool HasRequiredConstructor(INamedTypeSymbol type)
    {
        return type.InstanceConstructors.Any(
            static constructor => constructor.Parameters.Length is 2
                && constructor.Parameters.All(
                    static parameter => parameter.RefKind is RefKind.None
                        && parameter.Type.SpecialType is SpecialType.System_Int32));
    }

    private static bool HasAppendLiteral(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            bool found = current.GetMembers("AppendLiteral")
                .OfType<IMethodSymbol>()
                .Any(
                    static method => !method.IsStatic
                        && method.MethodKind is MethodKind.Ordinary
                        && method.Parameters.Length is 1
                        && method.Parameters[0].RefKind is RefKind.None
                        && method.Parameters[0].Type.SpecialType is SpecialType.System_String);

            if (found)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAppendFormatted(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            bool found = current.GetMembers("AppendFormatted")
                .OfType<IMethodSymbol>()
                .Any(
                    static method => !method.IsStatic
                        && method.MethodKind is MethodKind.Ordinary
                        && method.Parameters.Length >= 1);

            if (found)
            {
                return true;
            }
        }

        return false;
    }
}

