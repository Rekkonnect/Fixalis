// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class AvoidTuplesAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        // Every explicitly written tuple type is reported at the type syntax.
        // Nested tuple types are skipped so one declaration gets one diagnostic.
        context.RegisterSyntaxNodeAction(
            AnalyzeTupleType,
            SyntaxKind.TupleType);

        // Implicitly typed declarations have no tuple type syntax to point at,
        // so they are reported at the `var` type position instead.
        context.RegisterOperationAction(
            AnalyzeVariableDeclarator,
            OperationKind.VariableDeclarator);
        context.RegisterOperationAction(
            AnalyzeDeclarationExpression,
            OperationKind.DeclarationExpression);
        context.RegisterOperationAction(
            AnalyzeForEachLoop,
            OperationKind.Loop);
    }

    private void AnalyzeTupleType(SyntaxNodeAnalysisContext context)
    {
        var tupleType = (TupleTypeSyntax)context.Node;
        if (tupleType.Ancestors().OfType<TupleTypeSyntax>().Any())
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0021(tupleType.GetLocation()));
    }

    private void AnalyzeVariableDeclarator(OperationAnalysisContext context)
    {
        if (context.Operation is not IVariableDeclaratorOperation
            {
                Symbol: { } local,
                Syntax: VariableDeclaratorSyntax declarator,
            }
            || !ContainsTupleType(local.Type)
            || declarator.Parent is not VariableDeclarationSyntax declaration
            || !IsVar(declaration.Type)
            || declaration.DescendantNodes().OfType<TupleTypeSyntax>().Any())
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0021(declaration.Type.GetLocation()));
    }

    private void AnalyzeDeclarationExpression(OperationAnalysisContext context)
    {
        if (context.Operation is not IDeclarationExpressionOperation expression
            || expression.Syntax is not DeclarationExpressionSyntax
            {
                Type: var type,
                Designation: not ParenthesizedVariableDesignationSyntax,
            }
            || !IsVar(type)
            || !ContainsTupleType(expression.Type)
            || expression.Syntax.DescendantNodes().OfType<TupleTypeSyntax>().Any())
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0021(type.GetLocation()));
    }

    private void AnalyzeForEachLoop(OperationAnalysisContext context)
    {
        if (context.Operation is not IForEachLoopOperation
            {
                Syntax: ForEachStatementSyntax
                {
                    Type: var type,
                } statement,
            }
            || !IsVar(type)
            || statement.Expression.DescendantNodesAndSelf().OfType<TupleTypeSyntax>().Any())
        {
            return;
        }

        var local = context.Operation is IForEachLoopOperation loop
            ? loop.Locals.FirstOrDefault()
            : null;
        if (!ContainsTupleType(local?.Type))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0021(type.GetLocation()));
    }

    private static bool ContainsTupleType(ITypeSymbol? type)
    {
        if (type is null)
        {
            return false;
        }

        if (type is INamedTypeSymbol namedType)
        {
            if (namedType.IsTupleType)
            {
                return true;
            }

            return namedType.TypeArguments.Any(ContainsTupleType);
        }

        if (type is IArrayTypeSymbol arrayType)
        {
            return ContainsTupleType(arrayType.ElementType);
        }

        if (type is IPointerTypeSymbol pointerType)
        {
            return ContainsTupleType(pointerType.PointedAtType);
        }

        return false;
    }

    private static bool IsVar(TypeSyntax type)
    {
        return type is IdentifierNameSyntax
        {
            Identifier.ValueText: "var",
        };
    }
}

