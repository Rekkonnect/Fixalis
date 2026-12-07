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
public sealed class RedundantDictionaryLookupAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var mutation = (IInvocationOperation)context.Operation;

        if (!TryGetMutationReceiver(mutation, out var receiver))
        {
            return;
        }

        var semanticModel = context.Operation.SemanticModel;
        if (semanticModel is null)
        {
            return;
        }

        // The guard is the Contains/ContainsKey call in the condition of an
        // enclosing statement (if/while/do/for).
        foreach (var statement in mutation.Syntax.Ancestors())
        {
            var condition = GetCondition(statement);
            if (condition is null)
            {
                continue;
            }

            foreach (var invocation in condition.DescendantNodesAndSelf()
                .OfType<InvocationExpressionSyntax>())
            {
                if (semanticModel.GetOperation(
                        invocation, context.CancellationToken)
                    is not IInvocationOperation operation)
                {
                    continue;
                }

                if (!TryGetGuardReceiver(operation, out var guardReceiver))
                {
                    continue;
                }

                if (SameReceiver(guardReceiver, receiver))
                {
                    ReportDiagnostic(context,
                        DiagnosticsFactory.CreateFXL0062(mutation.Syntax.GetLocation()));
                    return;
                }
            }
        }
    }

    private static ExpressionSyntax? GetCondition(SyntaxNode statement)
    {
        return statement switch
        {
            IfStatementSyntax ifStatement => ifStatement.Condition,
            WhileStatementSyntax whileStatement => whileStatement.Condition,
            DoStatementSyntax doStatement => doStatement.Condition,
            ForStatementSyntax forStatement => forStatement.Condition,
            _ => null,
        };
    }

    private static bool TryGetGuardReceiver(
        IInvocationOperation invocation,
        out IOperation receiver)
    {
        receiver = default!;

        if (invocation.Instance is null)
        {
            return false;
        }

        switch (invocation.TargetMethod.Name)
        {
            // dict.ContainsKey(key)
            case "ContainsKey" when IsDictionaryType(invocation.Instance.Type):
                receiver = invocation.Instance;
                return true;

            // set.Contains(key)
            case "Contains" when IsSetType(invocation.Instance.Type):
                receiver = invocation.Instance;
                return true;

            // dict.Keys.Contains(key)
            case "Contains" when IsKeysCollection(invocation.Instance)
                && IsDictionaryType(((IPropertyReferenceOperation)invocation.Instance).Instance?.Type):
                receiver = ((IPropertyReferenceOperation)invocation.Instance).Instance!;
                return true;

            default:
                return false;
        }
    }

    private static bool TryGetMutationReceiver(
        IInvocationOperation invocation,
        out IOperation receiver)
    {
        receiver = default!;

        if (invocation.Instance is null)
        {
            return false;
        }

        if (invocation.TargetMethod.Name is not ("Add" or "Remove"))
        {
            return false;
        }

        if (IsDictionaryType(invocation.Instance.Type) || IsSetType(invocation.Instance.Type))
        {
            receiver = invocation.Instance;
            return true;
        }

        return false;
    }

    private static bool IsKeysCollection(IOperation operation)
    {
        return operation is IPropertyReferenceOperation
        {
            Property.Name: "Keys",
            Instance: not null,
        };
    }

    private static bool SameReceiver(IOperation first, IOperation second)
    {
        return GetSymbol(first) is { } firstSymbol
            && GetSymbol(second) is { } secondSymbol
            && SymbolEqualityComparer.Default.Equals(firstSymbol, secondSymbol);
    }

    private static ISymbol? GetSymbol(IOperation operation)
    {
        return operation switch
        {
            IParameterReferenceOperation parameterReference => parameterReference.Parameter,
            ILocalReferenceOperation localReference => localReference.Local,
            IFieldReferenceOperation fieldReference => fieldReference.Field,
            IPropertyReferenceOperation propertyReference => propertyReference.Property,
            _ => null,
        };
    }

    private static bool IsDictionaryType(ITypeSymbol? type)
    {
        return type is INamedTypeSymbol namedType
            && namedType.Name is "Dictionary" or "IDictionary" or "IReadOnlyDictionary"
            && namedType.ContainingNamespace.ToDisplayString()
                == "System.Collections.Generic";
    }

    private static bool IsSetType(ITypeSymbol? type)
    {
        return type is INamedTypeSymbol namedType
            && namedType.Name is "HashSet" or "SortedSet" or "ISet"
            && namedType.ContainingNamespace.ToDisplayString()
                == "System.Collections.Generic";
    }
}

