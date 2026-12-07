// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;

namespace Fixalis.InternalGenerators;

public sealed record NameOrSymbolExpression(SymbolInfo SymbolInfo, string? Name)
{
    public NameOrSymbolExpression(SymbolInfo symbolInfo)
        : this(symbolInfo, null) { }

    public NameOrSymbolExpression(string? name)
        : this(default, name) { }

    public bool Matches(ISymbol symbol)
    {
        if (SymbolInfoIsEmpty(SymbolInfo))
        {
            return symbol.Name == Name;
        }

        return symbol.Equals(SymbolInfo.Symbol, SymbolEqualityComparer.Default)
            || SymbolInfo.CandidateSymbols.Contains(symbol, SymbolEqualityComparer.Default)
            ;
    }

    private static bool SymbolInfoIsEmpty(SymbolInfo symbol)
    {
        return symbol.Symbol is null
            && symbol.CandidateSymbols.Length == 0
            ;
    }

    public static NameOrSymbolExpression GetNameOrSymbolExpression(
        ExpressionSyntax expression, SemanticModel semanticModel)
    {
        var operation = semanticModel.GetOperation(expression);
        return GetNameOrSymbolExpression(operation, semanticModel);
    }

    public static NameOrSymbolExpression GetNameOrSymbolExpression(
        IOperation? operation, SemanticModel semanticModel)
    {
        if (operation?.Kind is OperationKind.NameOf)
        {
            var nameofOperation = operation as INameOfOperation;
            var argumentSyntax = nameofOperation?.Argument.Syntax;
            if (argumentSyntax is not null)
            {
                var symbolInfo = semanticModel.GetSymbolInfo(argumentSyntax);
                return new(symbolInfo);
            }
        }

        return GetNameExpression(operation);
    }

    public static NameOrSymbolExpression GetNameExpression(IOperation? operation)
    {
        var valueString = operation?.ConstantValue.Value as string;
        return new(valueString);
    }

    public static ImmutableArray<NameOrSymbolExpression> GetNameOrSymbolExpressionList(
        CSharpSyntaxNode? node, SemanticModel semanticModel)
    {
        var operations = GetUnderlyingExpressionOperationList(node, semanticModel);
        return operations
            .Select(value => GetNameOrSymbolExpression(value, semanticModel))
            .ToImmutableArray();
    }

    public static ImmutableArray<NameOrSymbolExpression> GetNameExpressionList(
        CSharpSyntaxNode? node, SemanticModel semanticModel)
    {
        var operations = GetUnderlyingExpressionOperationList(node, semanticModel);
        return operations
            .Select(GetNameExpression)
            .ToImmutableArray();
    }

    private static IEnumerable<IOperation> GetUnderlyingExpressionOperationList(
        CSharpSyntaxNode? node, SemanticModel semanticModel)
    {
        if (node is null)
        {
            return [];
        }

        var operation = semanticModel.GetOperation(node);
        switch (operation?.Kind)
        {
            case OperationKind.CollectionExpression:
                var collectionExpressionOperation = (ICollectionExpressionOperation)operation;
                return collectionExpressionOperation.Elements;

            case OperationKind.ArrayCreation:
                var arrayCreationOperation = (IArrayCreationOperation)operation;
                var arrayCreationInitializerValues = arrayCreationOperation
                    .Initializer?.ElementValues ?? [];
                return arrayCreationInitializerValues;
        }

        return [];
    }
}

