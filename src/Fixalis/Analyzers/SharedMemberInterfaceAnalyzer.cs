// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports public instance member sets that two unrelated types share closely
/// enough to suggest a common interface.
/// <para>
/// Only members declared directly on the type are indexed; inherited members,
/// explicit interface implementations, fields and indexers are deliberately
/// excluded to keep the opt-in rule conservative.
/// </para>
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class SharedMemberInterfaceAnalyzer
    : FixalisDiagnosticAnalyzer
{
    /// <summary>
    /// Minimum number of shared public instance member signatures for a pair of
    /// unrelated types to be considered a shared contract.
    /// </summary>
    public const int MinimumSharedMembers = 5;

    /// <summary>
    /// Minimum number of the shared members that must be methods. Properties
    /// and events alone are too weak a contract to suggest an interface.
    /// </summary>
    public const int MinimumSharedMethods = 2;

    /// <summary>
    /// The shared set must cover at least this share of the smaller surface.
    /// </summary>
    public const double MinimumSmallerSurfaceCoverage = 0.8;

    /// <summary>
    /// Maximum reports per compilation. The rule is opt-in Info and must never
    /// flood a large solution.
    /// </summary>
    public const int MaximumReports = 20;

    /// <summary>
    /// Public member names that are too common to imply a shared contract.
    /// </summary>
    private static readonly string[] NoiseMemberNames =
    [
        "Id",
        "Name",
        "CreatedAt",
    ];

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterCompilationStartAction(static compilationContext =>
        {
            var surfaces = new ConcurrentBag<TypeSurface>();

            compilationContext.RegisterSymbolAction(
                symbolContext =>
                {
                    if (symbolContext.Symbol is not INamedTypeSymbol type)
                    {
                        return;
                    }

                    var surface = TypeSurface.TryCreate(type);
                    if (surface is not null)
                    {
                        surfaces.Add(surface);
                    }
                },
                SymbolKind.NamedType);

            compilationContext.RegisterCompilationEndAction(
                endContext => ReportSharedContracts(endContext, surfaces));
        });
    }

    private static void ReportSharedContracts(
        CompilationAnalysisContext context,
        ConcurrentBag<TypeSurface> bag)
    {
        if (bag.IsEmpty)
        {
            return;
        }

        var surfaces = bag
            .OrderBy(static surface => surface.Location.SourceTree?.FilePath, StringComparer.Ordinal)
            .ThenBy(static surface => surface.Location.SourceSpan.Start)
            .ToList();

        if (surfaces.Count < 2)
        {
            return;
        }

        var parents = Enumerable.Range(0, surfaces.Count).ToArray();
        for (int firstIndex = 0; firstIndex < surfaces.Count - 1; firstIndex++)
        {
            for (int secondIndex = firstIndex + 1; secondIndex < surfaces.Count; secondIndex++)
            {
                if (Qualifies(surfaces[firstIndex], surfaces[secondIndex]))
                {
                    Union(parents, firstIndex, secondIndex);
                }
            }
        }

        var groups = Enumerable.Range(0, surfaces.Count)
            .GroupBy(index => Find(parents, index))
            .Where(static group => group.Count() >= 2)
            .OrderBy(static group => group.Min())
            .ToList();

        int reports = 0;
        foreach (var group in groups)
        {
            if (reports >= MaximumReports)
            {
                break;
            }

            var groupSurfaces = group
                .Select(index => surfaces[index])
                .OrderBy(static surface => surface.Location.SourceTree?.FilePath, StringComparer.Ordinal)
                .ThenBy(static surface => surface.Location.SourceSpan.Start)
                .ToList();

            var groupNames = string.Join(
                ", ",
                groupSurfaces
                    .Select(static surface => surface.Type.ToDisplayString())
                    .OrderBy(static name => name, StringComparer.Ordinal));

            foreach (var surface in groupSurfaces)
            {
                if (reports >= MaximumReports)
                {
                    break;
                }

                ReportDiagnostic(
                    context,
                    DiagnosticsFactory.CreateFXL0078(surface.Location, groupNames));
                reports++;
            }
        }
    }

    private static bool Qualifies(TypeSurface first, TypeSurface second)
    {
        if (SymbolEqualityComparer.Default.Equals(first.Type, second.Type))
        {
            return false;
        }

        if (HaveCommonCustomBase(first.Type, second.Type)
            || HaveCommonInterface(first.Type, second.Type))
        {
            return false;
        }

        int sharedCount = 0;
        int sharedMethodCount = 0;
        foreach (string signature in first.Signatures)
        {
            if (!second.Signatures.Contains(signature))
            {
                continue;
            }

            sharedCount++;
            if (signature.StartsWith("M:", StringComparison.Ordinal))
            {
                sharedMethodCount++;
            }
        }

        if (sharedCount < MinimumSharedMembers
            || sharedMethodCount < MinimumSharedMethods)
        {
            return false;
        }

        int smallerSurface = Math.Min(first.Signatures.Count, second.Signatures.Count);
        return sharedCount >= smallerSurface * MinimumSmallerSurfaceCoverage;
    }

    private static bool HaveCommonCustomBase(
        INamedTypeSymbol first,
        INamedTypeSymbol second)
    {
        var firstBases = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        for (var baseType = first.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType.SpecialType is SpecialType.System_Object
                or SpecialType.System_ValueType
                or SpecialType.System_Enum)
            {
                break;
            }

            firstBases.Add(baseType);
        }

        for (var baseType = second.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType.SpecialType is SpecialType.System_Object
                or SpecialType.System_ValueType
                or SpecialType.System_Enum)
            {
                break;
            }

            if (firstBases.Contains(baseType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HaveCommonInterface(
        INamedTypeSymbol first,
        INamedTypeSymbol second)
    {
        foreach (var @interface in first.AllInterfaces)
        {
            if (second.AllInterfaces.Contains(@interface, SymbolEqualityComparer.Default))
            {
                return true;
            }
        }

        return false;
    }

    private static int Find(int[] parents, int index)
    {
        while (parents[index] != index)
        {
            parents[index] = parents[parents[index]];
            index = parents[index];
        }

        return index;
    }

    private static void Union(int[] parents, int first, int second)
    {
        int firstRoot = Find(parents, first);
        int secondRoot = Find(parents, second);
        if (firstRoot != secondRoot)
        {
            parents[secondRoot] = firstRoot;
        }
    }

    private static string GetSignature(IMethodSymbol method)
    {
        var definition = method.OriginalDefinition;
        string parameters = string.Join(",", definition.Parameters.Select(GetParameterSignature));
        return $"M:{definition.Name}`{definition.TypeParameters.Length}"
            + $"({parameters}):{GetTypeName(definition.ReturnType)}";
    }

    private static string GetSignature(IPropertySymbol property)
        => $"P:{property.Name}:{GetTypeName(property.Type)}";

    private static string GetSignature(IEventSymbol @event)
        => $"E:{@event.Name}:{GetTypeName(@event.Type)}";

    private static string GetParameterSignature(IParameterSymbol parameter)
    {
        string parametersModifier = parameter.IsParams ? "params " : string.Empty;
        return $"{parametersModifier}{parameter.RefKind}:{GetTypeName(parameter.Type)}";
    }

    private static string GetTypeName(ITypeSymbol type)
        => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private sealed class TypeSurface
    {
        private TypeSurface(
            INamedTypeSymbol type,
            HashSet<string> signatures,
            Location location)
        {
            Type = type;
            Signatures = signatures;
            Location = location;
        }

        public INamedTypeSymbol Type { get; }
        public HashSet<string> Signatures { get; }
        public Location Location { get; }

        public static TypeSurface? TryCreate(INamedTypeSymbol type)
        {
            var location = type.Locations.FirstOrDefault(static location => location.IsInSource);
            if (location is null || type.IsImplicitlyDeclared || GeneratedCodeHelpers.IsGenerated(type))
            {
                return null;
            }

            if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct))
            {
                return null;
            }

            var signatures = new HashSet<string>(StringComparer.Ordinal);
            foreach (var member in type.GetMembers())
            {
                if (member.IsStatic
                    || member.DeclaredAccessibility is not Accessibility.Public
                    || IsNoise(member.Name))
                {
                    continue;
                }

                switch (member)
                {
                    case IMethodSymbol { MethodKind: MethodKind.Ordinary } method:
                        signatures.Add(GetSignature(method));
                        break;

                    case IPropertySymbol { IsIndexer: false } property:
                        signatures.Add(GetSignature(property));
                        break;

                    case IEventSymbol @event:
                        signatures.Add(GetSignature(@event));
                        break;
                }
            }

            return signatures.Count < MinimumSharedMembers
                ? null
                : new TypeSurface(type, signatures, location);
        }

        private static bool IsNoise(string name)
        {
            foreach (string noiseName in NoiseMemberNames)
            {
                if (string.Equals(name, noiseName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

