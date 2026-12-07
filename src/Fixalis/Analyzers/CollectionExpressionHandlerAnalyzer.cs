// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Linq;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports collection expression targets and builders whose contract is
/// ambiguous even though the declaration itself compiles.
/// <para>
/// The rule deliberately implements two narrow checks:
/// </para>
/// <list type="number">
/// <item>
/// A type annotated with <c>[CollectionBuilder]</c> whose named builder method
/// is resolvable in source must expose a <c>static</c> method returning the
/// annotated type. The method is reported only when it exists and fails that
/// shape; an unresolved method is ignored because it may live in metadata or
/// be supplied by another compilation.
/// </item>
/// <item>
/// A source class or struct that declares a public instance <c>Add</c> method
/// but does not implement <c>System.Collections.IEnumerable</c> is reported at
/// the type name. Such a type cannot be used as a collection initializer or
/// collection expression target, so the public <c>Add</c> advertises a
/// collection contract that does not exist. Abstract and static types are
/// excluded because their <c>Add</c> is not a usable mutator.
/// </item>
/// </list>
/// <para>
/// The builder parameter shape is not checked. The compiler only validates the
/// last parameter when a collection expression is bound, and this analyzer stays
/// conservative at the declaration site.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class CollectionExpressionHandlerAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string CollectionBuilderAttributeName =
        "System.Runtime.CompilerServices.CollectionBuilderAttribute";

    private const string EnumerableMetadataName = "System.Collections.IEnumerable";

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
        // The action is registered for SymbolKind.NamedType, so the cast is total.
        var type = (INamedTypeSymbol)context.Symbol;

        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct))
        {
            return;
        }

        var collectionBuilder = FindCollectionBuilderAttribute(type);
        if (collectionBuilder is not null)
        {
            AnalyzeCollectionBuilder(context, type, collectionBuilder);
            return;
        }

        AnalyzePublicAddContract(context, type);
    }

    private static AttributeData? FindCollectionBuilderAttribute(INamedTypeSymbol type)
    {
        return type.GetAttributes().FirstOrDefault(
            static attribute => attribute.AttributeClass?.ToDisplayString()
                == CollectionBuilderAttributeName);
    }

    private void AnalyzeCollectionBuilder(
        SymbolAnalysisContext context,
        INamedTypeSymbol attributedType,
        AttributeData attribute)
    {
        if (attribute.ConstructorArguments.Length is not 2)
        {
            return;
        }

        if (attribute.ConstructorArguments[0].Value is not INamedTypeSymbol builderType
            || builderType.IsUnboundGenericType)
        {
            return;
        }

        if (attribute.ConstructorArguments[1].Value is not string methodName
            || string.IsNullOrEmpty(methodName))
        {
            return;
        }

        var methods = builderType.GetMembers(methodName)
            .OfType<IMethodSymbol>()
            .Where(static method => method.MethodKind is MethodKind.Ordinary)
            .ToList();

        if (methods.Count is 0)
        {
            // The compiler reports the missing method at the call site, and
            // the method may be declared in metadata or another source tree.
            return;
        }

        bool hasValidBuilder = methods.Any(
            method => method.IsStatic
                && SymbolEqualityComparer.Default.Equals(method.ReturnType, attributedType));

        if (hasValidBuilder)
        {
            return;
        }

        var location = methods[0].Locations.FirstOrDefault(static location => location.IsInSource);
        if (location is not null)
        {
            ReportDiagnostic(context, DiagnosticsFactory.CreateFXL0076(location));
        }
    }

    private void AnalyzePublicAddContract(SymbolAnalysisContext context, INamedTypeSymbol type)
    {
        if (type.IsStatic
            || type.IsAbstract
            || type.IsImplicitlyDeclared
            || ImplementsEnumerable(type))
        {
            return;
        }

        bool hasPublicAdd = type.GetMembers("Add")
            .OfType<IMethodSymbol>()
            .Any(
                static method => method.MethodKind is MethodKind.Ordinary
                    && !method.IsStatic
                    && method.DeclaredAccessibility is Accessibility.Public);

        if (!hasPublicAdd)
        {
            return;
        }

        var location = type.Locations.FirstOrDefault(static location => location.IsInSource);
        if (location is not null)
        {
            ReportDiagnostic(context, DiagnosticsFactory.CreateFXL0076(location));
        }
    }

    private static bool ImplementsEnumerable(INamedTypeSymbol type)
    {
        return type.AllInterfaces.Any(
            static @interface => @interface.ToDisplayString() == EnumerableMetadataName);
    }
}

