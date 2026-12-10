// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports <c>with</c> assignments that do not follow the declaration order of
/// the assigned members.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class WithExpressionMemberOrderAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeWith,
            OperationKind.With);
    }

    private void AnalyzeWith(OperationAnalysisContext context)
    {
        var with = (IWithOperation)context.Operation;
        var order = GetMemberOrder(with.Type);
        int last = -1;

        foreach (var operation in with.Initializer.Initializers)
        {
            ISymbol? target = operation switch
            {
                IAssignmentOperation
                {
                    Target: IPropertyReferenceOperation propertyReference,
                } => propertyReference.Property.OriginalDefinition,
                IAssignmentOperation
                {
                    Target: IFieldReferenceOperation fieldReference,
                } => fieldReference.Field.OriginalDefinition,
                _ => null,
            };

            if (target is null || !order.TryGetValue(target, out int current))
            {
                continue;
            }

            if (current < last)
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0084(operation.Syntax.GetLocation()));
                return;
            }

            last = current;
        }
    }

    private static Dictionary<ISymbol, int> GetMemberOrder(ITypeSymbol? type)
    {
        var order = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);

        if (type is not INamedTypeSymbol namedType)
        {
            return order;
        }

        int index = 0;
        foreach (var member in namedType.GetMembers())
        {
            if (member is IPropertySymbol or IFieldSymbol)
            {
                order[member.OriginalDefinition] = index++;
            }
        }

        return order;
    }
}

