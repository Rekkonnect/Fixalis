// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class EqualityContractAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
        context.RegisterSymbolAction(AnalyzeMethod, SymbolKind.Method);
    }

    private static void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;

        if (!CanDeclareEqualityContract(type))
        {
            return;
        }

        // IEquatable<T> adds a strongly typed Equals overload. Object.Equals
        // must agree with it, otherwise equality depends on the call site.
        if (!ImplementsIEquatable(type) || HasObjectEqualsOverride(type))
        {
            return;
        }

        Report(context, type, DiagnosticsFactory.CreateFXL0112);
    }

    private static void AnalyzeMethod(SymbolAnalysisContext context)
    {
        var method = (IMethodSymbol)context.Symbol;
        var type = method.ContainingType;

        if (type is null || !CanDeclareEqualityContract(type))
        {
            return;
        }

        if (IsObjectEqualsOverride(method))
        {
            // A hash code that disagrees with Equals breaks every hash-based
            // collection, so the pair must be overridden together.
            if (!HasGetHashCodeOverride(type))
            {
                Report(context, method, DiagnosticsFactory.CreateFXL0070);
            }

            return;
        }

        // A user-defined == makes equality explicit; without any Equals
        // member the operator is the only equality definition on the type.
        if (IsEqualityOperator(method) && !HasEqualsMethod(type))
        {
            Report(context, method, DiagnosticsFactory.CreateFXL0113);
        }
    }

    private static bool CanDeclareEqualityContract(INamedTypeSymbol type)
    {
        // Records and record structs synthesize Equals, GetHashCode and the
        // equality operators, so there is no source-level contract to complete.
        if (type.IsRecord)
        {
            return false;
        }

        // ValueType supplies the default equality members for plain structs.
        if (type.TypeKind != TypeKind.Class)
        {
            return false;
        }

        return type.Locations.Length > 0;
    }

    private static bool ImplementsIEquatable(INamedTypeSymbol type)
    {
        return type.AllInterfaces.Any(interfaceType =>
            interfaceType.OriginalDefinition.ToDisplayString() == "System.IEquatable<T>");
    }

    private static bool HasObjectEqualsOverride(INamedTypeSymbol type)
    {
        return type.GetMembers("Equals")
            .OfType<IMethodSymbol>()
            .Any(IsObjectEqualsOverride);
    }

    private static bool HasGetHashCodeOverride(INamedTypeSymbol type)
    {
        return type.GetMembers("GetHashCode")
            .OfType<IMethodSymbol>()
            .Any(method =>
                method.IsOverride
                && !method.IsStatic
                && method.Parameters.Length == 0
                && method.ReturnType.SpecialType == SpecialType.System_Int32);
    }

    private static bool HasEqualsMethod(INamedTypeSymbol type)
    {
        if (HasObjectEqualsOverride(type) || ImplementsIEquatable(type))
        {
            return true;
        }

        // A plain Equals overload without an interface implementation still
        // gives the equality operator a single definition to delegate to.
        return type.GetMembers("Equals")
            .OfType<IMethodSymbol>()
            .Any(method =>
                !method.IsStatic
                && method.ReturnType.SpecialType == SpecialType.System_Boolean
                && method.Parameters.Length == 1);
    }

    private static bool IsObjectEqualsOverride(IMethodSymbol method)
    {
        return method.Name == "Equals"
            && method.IsOverride
            && !method.IsStatic
            && method.Parameters.Length == 1
            && method.Parameters[0].Type.SpecialType == SpecialType.System_Object
            && method.ReturnType.SpecialType == SpecialType.System_Boolean;
    }

    private static bool IsEqualityOperator(IMethodSymbol method)
    {
        return method.Name == "op_Equality"
            && method.MethodKind == MethodKind.UserDefinedOperator;
    }

    private static void Report(
        SymbolAnalysisContext context,
        ISymbol symbol,
        Func<Location, Diagnostic> createDiagnostic)
    {
        var location = symbol.Locations.FirstOrDefault();
        if (location is not null)
        {
            ReportDiagnostic(context, createDiagnostic(location));
        }
    }
}

