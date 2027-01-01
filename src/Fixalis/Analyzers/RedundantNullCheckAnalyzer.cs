// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class RedundantNullCheckAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeBinaryExpression,
            OperationKind.BinaryOperator);
        context.RegisterSyntaxNodeAction(
            AnalyzeIsPattern,
            SyntaxKind.ConstantPattern);
    }

    private void AnalyzeBinaryExpression(OperationAnalysisContext context)
    {
        var binaryOperation = (IBinaryOperation)context.Operation;
        if (binaryOperation.OperatorKind is not (BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals))
        {
            return;
        }

        var leftType = binaryOperation.LeftOperand.Type;
        var rightType = binaryOperation.RightOperand.Type;

        if (leftType is null || rightType is null)
        {
            return;
        }

        var leftIsNull = IsNullConstant(binaryOperation.LeftOperand);
        var rightIsNull = IsNullConstant(binaryOperation.RightOperand);

        if (!leftIsNull && !rightIsNull)
        {
            return;
        }

        // An overloaded equality operator may implement special null semantics
        // (Unity's GameObject is the canonical example). The check is then
        // intentional, not redundant.
        if (binaryOperation.OperatorMethod is { } operatorMethod
            && !IsSafeEqualityOperator(operatorMethod))
        {
            return;
        }

        var nonNullOperand = leftIsNull ? binaryOperation.RightOperand : binaryOperation.LeftOperand;
        if (nonNullOperand.Type is null)
        {
            return;
        }

        var symbol = GetSymbol(nonNullOperand);
        if (symbol is null)
        {
            return;
        }

        if (IsNonNullableReferenceType(nonNullOperand.Type))
        {
            var nullOperand = leftIsNull
                ? binaryOperation.LeftOperand
                : binaryOperation.RightOperand;
            var location = nullOperand.Syntax.GetLocation();
            var symbolName = GetSymbolName(symbol);
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0018(location, symbolName));
        }
    }

    private void AnalyzeIsPattern(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not ConstantPatternSyntax
            {
                Expression.RawKind: (int)SyntaxKind.NullLiteralExpression,
                Parent: IsPatternExpressionSyntax { Expression: { } expression },
            })
        {
            return;
        }

        var valueOperation = context.SemanticModel.GetOperation(expression, context.CancellationToken);
        var symbol = context.SemanticModel.GetSymbolInfo(expression, context.CancellationToken).Symbol;
        if (symbol is null ||
            (!IsNonNullableReferenceType(valueOperation?.Type) && !HasExplicitNonNullableReferenceType(symbol)))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0018(context.Node.GetLocation(), GetSymbolName(symbol)));
    }
    private static bool HasExplicitNonNullableReferenceType(ISymbol symbol)
    {
        var type = symbol switch
        {
            IParameterSymbol parameter => parameter.Type,
            ILocalSymbol local => local.Type,
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            _ => null,
        };

        if (type is null || type.IsValueType)
        {
            return false;
        }

        var syntax = symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax();
        return syntax switch
        {
            ParameterSyntax { Type: not NullableTypeSyntax } => true,
            VariableDeclaratorSyntax declarator when declarator.Parent is VariableDeclarationSyntax
                { Type: not NullableTypeSyntax } => true,
            _ => false,
        };
    }
    private static ISymbol? GetSymbol(IOperation operation)
    {
        if (operation is ILocalReferenceOperation local)
        {
            return local.Local;
        }
        if (operation is IParameterReferenceOperation param)
        {
            return param.Parameter;
        }
        if (operation is IFieldReferenceOperation field)
        {
            return field.Field;
        }
        if (operation is IPropertyReferenceOperation prop)
        {
            return prop.Property;
        }
        return null;
    }

    private static bool IsNullConstant(IOperation operation)
    {
        return operation.ConstantValue.HasValue && operation.ConstantValue.Value is null;
    }

    private static bool IsSafeEqualityOperator(IMethodSymbol method)
    {
        return method.ContainingType.SpecialType
            is SpecialType.System_String
                or SpecialType.System_Delegate
                or SpecialType.System_MulticastDelegate;
    }

    private static bool IsNonNullableReferenceType(ITypeSymbol? type)
    {
        if (type is null)
        {
            return false;
        }

        if (type.IsValueType)
        {
            return false;
        }

        if (type.NullableAnnotation == NullableAnnotation.NotAnnotated)
        {
            return true;
        }

        return false;
    }

    private static string GetSymbolName(ISymbol symbol)
    {
        return symbol switch
        {
            ILocalSymbol local => local.Name,
            IParameterSymbol param => param.Name,
            IFieldSymbol field => field.Name,
            IPropertySymbol prop => prop.Name,
            _ => symbol.ToDisplayString()
        };
    }
}

