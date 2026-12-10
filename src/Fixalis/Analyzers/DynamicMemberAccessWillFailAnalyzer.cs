// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Semantic;
using Fixalis.Core.Utilities;
using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DynamicMemberAccessWillFailAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string DynamicMetaObjectProviderTypeName = "System.Dynamic.IDynamicMetaObjectProvider";

    private readonly CodeFlowGraphCache _flowGraphCache = new();

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeDynamicMemberReference,
            OperationKind.DynamicMemberReference);
    }

    private void AnalyzeDynamicMemberReference(OperationAnalysisContext context)
    {
        var reference = (IDynamicMemberReferenceOperation)context.Operation;
        if (reference.Instance is null || string.IsNullOrEmpty(reference.MemberName))
        {
            return;
        }

        var semanticModel = context.Operation.SemanticModel;
        var containingDeclaration = reference.Syntax.GetContainingDeclaration();
        CodeFlowGraph? flowGraph = null;
        if (semanticModel is not null && containingDeclaration is not null)
        {
            // Reuse the graph across every dynamic access in the same
            // declaration instead of walking the body for each reference.
            flowGraph = _flowGraphCache.GetOrBuild(
                containingDeclaration, semanticModel, context.CancellationToken);
        }

        var exactType = TryGetExactType(reference.Instance, context, flowGraph);
        if (exactType is null)
        {
            // Blind dynamic access is unsafe outside a try block. We cannot know
            // whether the member exists, so warn instead of staying silent.
            if (!IsInsideTryBlock(flowGraph, reference.Syntax))
            {
                Report(context, reference);
            }
            return;
        }

        if (ImplementsDynamicMetaObjectProvider(exactType))
        {
            // ExpandoObject and custom DLR objects handle member binding themselves.
            return;
        }

        var members = GetMembersInHierarchy(exactType, reference.MemberName)
            .Where(IsPubliclyAccessible)
            .ToList();

        if (members.Count == 0)
        {
            Report(context, reference);
            return;
        }

        if (reference.Parent is IDynamicInvocationOperation invocation)
        {
            if (!HasCompatibleMethod(members, invocation))
            {
                Report(context, reference);
            }
            return;
        }

        if (reference.Parent is ISimpleAssignmentOperation assignment
            && assignment.Target == reference)
        {
            if (!HasWritableMember(members))
            {
                Report(context, reference);
            }
            return;
        }

        if (!HasReadableMember(members))
        {
            Report(context, reference);
        }
    }

    private static ITypeSymbol? TryGetExactType(
        IOperation instance,
        OperationAnalysisContext context,
        CodeFlowGraph? flowGraph)
    {
        instance = UnwrapConversions(instance);

        if (instance is IObjectCreationOperation creation)
        {
            return creation.Type;
        }

        if (instance is not ILocalReferenceOperation localReference
            || flowGraph is null)
        {
            return null;
        }

        var write = flowGraph.FindLastDominatingWrite(
            localReference.Local, localReference.Syntax.SpanStart);
        return GetExactTypeFromExpression(write?.Value);
    }

    private static bool IsInsideTryBlock(
        CodeFlowGraph? flowGraph,
        SyntaxNode node)
    {
        if (flowGraph is not null)
        {
            return flowGraph.IsInsideTryBlock(node.SpanStart);
        }

        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is TryStatementSyntax tryStatement
                && tryStatement.Block.Span.Contains(node.Span))
            {
                return true;
            }
        }

        return false;
    }

    private static ITypeSymbol? GetExactTypeFromExpression(IOperation? operation)
    {
        if (operation is null)
        {
            return null;
        }

        operation = UnwrapConversions(operation);

        // Only treat the value as an exact type when the expression constructs
        // it or the type is sealed. A non-sealed static type may be a subtype at
        // runtime, so member existence on that type is not a reliable prediction.
        if (operation is IObjectCreationOperation)
        {
            return operation.Type;
        }

        return operation.Type is INamedTypeSymbol { IsSealed: true } sealedType
            ? sealedType
            : null;
    }

    private static bool ImplementsDynamicMetaObjectProvider(ITypeSymbol type)
    {
        return type.AllInterfaces.Any(
            static implementedInterface =>
                implementedInterface.ToDisplayString() == DynamicMetaObjectProviderTypeName);
    }

    private static IEnumerable<ISymbol> GetMembersInHierarchy(
        ITypeSymbol type,
        string memberName)
    {
        for (var currentType = type as INamedTypeSymbol;
            currentType is not null;
            currentType = currentType.BaseType)
        {
            foreach (var member in currentType.GetMembers(memberName))
            {
                yield return member;
            }
        }
    }

    private static bool IsPubliclyAccessible(ISymbol member)
    {
        return member.DeclaredAccessibility is Accessibility.Public;
    }

    private static bool HasReadableMember(IReadOnlyList<ISymbol> members)
    {
        return members.Any(static member => member switch
        {
            IPropertySymbol property => property.GetMethod is { DeclaredAccessibility: Accessibility.Public },
            IFieldSymbol field => !field.IsConst,
            _ => false,
        });
    }

    private static bool HasWritableMember(IReadOnlyList<ISymbol> members)
    {
        return members.Any(static member => member switch
        {
            IPropertySymbol property => property.SetMethod is { DeclaredAccessibility: Accessibility.Public },
            IFieldSymbol field => !field.IsConst && !field.IsReadOnly,
            _ => false,
        });
    }

    private static bool HasCompatibleMethod(
        IReadOnlyList<ISymbol> members,
        IDynamicInvocationOperation invocation)
    {
        int argumentCount = invocation.Arguments.Length;

        foreach (var method in members.OfType<IMethodSymbol>())
        {
            if (!IsPubliclyAccessible(method) || method.IsStatic)
            {
                continue;
            }

            if (!HasCompatibleArity(method, argumentCount))
            {
                continue;
            }

            if (HasCompatibleArgumentTypes(method, invocation))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasCompatibleArity(IMethodSymbol method, int argumentCount)
    {
        if (method.Parameters.IsDefaultOrEmpty)
        {
            return argumentCount is 0;
        }

        int requiredCount = method.Parameters.Count(
            static parameter => !parameter.IsOptional && !parameter.IsParams);
        int totalCount = method.Parameters.Length;

        if (method.Parameters[^1].IsParams)
        {
            return argumentCount >= requiredCount;
        }

        return argumentCount >= requiredCount && argumentCount <= totalCount;
    }

    private static bool HasCompatibleArgumentTypes(
        IMethodSymbol method,
        IDynamicInvocationOperation invocation)
    {
        if (method.Parameters.IsDefaultOrEmpty
            || method.Parameters[^1].IsParams
            || method.Parameters.Length != invocation.Arguments.Length)
        {
            // Params/optional expansion and overloaded conversions are left to
            // the runtime binder; the arity check is the reliable part here.
            return true;
        }

        for (int i = 0; i < method.Parameters.Length; i++)
        {
            var parameter = method.Parameters[i];
            IOperation argumentValue = invocation.Arguments[i];
            var argumentType = argumentValue.Type;

            if (argumentType is null
                || argumentType.TypeKind is TypeKind.Dynamic
                || parameter.Type.SpecialType is SpecialType.System_Object)
            {
                continue;
            }

            if (argumentValue.ConstantValue is { HasValue: true, Value: null }
                && (parameter.Type.IsReferenceType || IsNullable(parameter.Type)))
            {
                continue;
            }

            if (parameter.Type.ToDisplayString() == argumentType.ToDisplayString())
            {
                continue;
            }

            if (IsNumeric(argumentType) && IsNumeric(parameter.Type))
            {
                continue;
            }

            if (argumentType.IsReferenceType && parameter.Type.IsReferenceType)
            {
                // A reference subtype may satisfy the parameter; the runtime
                // binder verifies this at invocation time.
                continue;
            }

            return false;
        }

        return true;
    }

    private static bool IsNumeric(ITypeSymbol type)
    {
        return type.SpecialType is
            SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64
            or SpecialType.System_Single
            or SpecialType.System_Double
            or SpecialType.System_Decimal;
    }

    private static bool IsNullable(ITypeSymbol type)
    {
        return type.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T;
    }

    private static IOperation UnwrapConversions(IOperation operation)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    private static void Report(OperationAnalysisContext context, IDynamicMemberReferenceOperation reference)
    {
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0029(reference.Syntax.GetLocation()));
    }
}

