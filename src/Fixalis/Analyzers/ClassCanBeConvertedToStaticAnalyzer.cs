// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
public sealed class ClassCanBeConvertedToStaticAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        RegisterNodeActions(context);
    }

    private void RegisterNodeActions(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeClassDeclaration,
            SyntaxKind.ClassDeclaration);
    }

    private void AnalyzeClassDeclaration(
        SyntaxNodeAnalysisContext context)
    {
        var node = context.Node;
        if (node is ClassDeclarationSyntax declaration
            && declaration.Modifiers.HasStaticModifier())
        {
            return;
        }

        var declaredSymbol = context.SemanticModel.GetDeclaredSymbol(node);
        if (declaredSymbol is not INamedTypeSymbol
            {
                TypeKind: TypeKind.Class,
                IsAbstract: false,
            } declaredClass)
        {
            return;
        }

        var classHasBaseTypes = ClassHasAnyBaseTypes(declaredClass);
        if (classHasBaseTypes)
        {
            return;
        }

        if (HasNestedInstanceDeclarations(declaredClass))
        {
            return;
        }

        var location = node.GetDeclarationIdentifier()?.GetLocation();
        FixalisAssert.NotNull(location);
        var diagnostic = DiagnosticsFactory.CreateFXL0005(location);
        ReportDiagnostic(context, diagnostic);
    }

    private static bool ClassHasAnyBaseTypes(INamedTypeSymbol declaredClass)
    {
        return declaredClass.BaseType is not { SpecialType: SpecialType.System_Object }
            || declaredClass.AllInterfaces.Any();
    }

    private static bool HasNestedInstanceDeclarations(INamedTypeSymbol declaredClass)
    {
        foreach (var member in declaredClass.GetMembers())
        {
            switch (member)
            {
                case IFieldSymbol:
                case IPropertySymbol:
                case IEventSymbol:
                case IMethodSymbol { MethodKind: MethodKind.Ordinary }:
                    break;

                // Ignore other nested declarations
                default:
                    continue;
            }

            if (!member.IsStatic)
            {
                return true;
            }
        }

        return false;
    }
}

