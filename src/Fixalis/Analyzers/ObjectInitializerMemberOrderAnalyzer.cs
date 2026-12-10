// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports object initializer assignments that do not follow the declaration
/// order of the initialized members.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ObjectInitializerMemberOrderAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeObjectCreation,
            OperationKind.ObjectCreation);
    }

    private void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        var creation = (IObjectCreationOperation)context.Operation;
        if (creation.Initializer is null)
        {
            return;
        }

        var order = GetMemberOrder(creation.Type);
        int last = -1;

        foreach (var operation in creation.Initializer.Initializers)
        {
            if (operation is not IAssignmentOperation assignment)
            {
                continue;
            }

            ISymbol? target = assignment.Target switch
            {
                IPropertyReferenceOperation propertyReference
                    => propertyReference.Property.OriginalDefinition,
                IFieldReferenceOperation fieldReference
                    => fieldReference.Field.OriginalDefinition,
                _ => null,
            };

            if (target is null || !order.TryGetValue(target, out int current))
            {
                continue;
            }

            if (current < last)
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0083(operation.Syntax.GetLocation()));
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

