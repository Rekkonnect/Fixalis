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
public sealed class DefaultInterfaceMethodNotSupportedAnalyzer
    : FixalisDiagnosticAnalyzer
{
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

        if (method.ContainingType is not { TypeKind: TypeKind.Interface })
        {
            return;
        }

        if (method.IsAbstract || method.IsExtern)
        {
            return;
        }

        // Default interface methods require runtime support. Modern .NET
        // runtimes have it; .NET Framework does not.
        if (SupportsDefaultInterfaceMethods(context.Compilation))
        {
            return;
        }

        var location = method.Locations.FirstOrDefault();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0047(location));
        }
    }

    private static bool SupportsDefaultInterfaceMethods(Compilation compilation)
    {
        var identity = compilation.GetSpecialType(SpecialType.System_Object)
            .ContainingAssembly?.Identity;

        // .NET Framework ships its core types in mscorlib and does not support
        // default interface methods. Any other target is treated as supporting
        // them; the C# compiler itself reports CS8701 where it does not.
        return identity?.Name != "mscorlib";
    }
}
