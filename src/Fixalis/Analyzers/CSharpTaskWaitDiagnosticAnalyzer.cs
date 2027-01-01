// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Semantic;
using Fixalis.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using System.Runtime.CompilerServices;

namespace Fixalis.Analyzers;

public abstract class CSharpTaskWaitDiagnosticAnalyzer : FixalisDiagnosticAnalyzer
{
    protected static bool IsTaskWait(IMethodSymbol targetMethod)
    {
        // global::System.Threading.Tasks.Task
        return targetMethod.Name is nameof(Task.Wait)
            && targetMethod.ContainingType is { Name: nameof(Task) } and var taskType
            && taskType.ContainingNamespace.HasQualifiedName("System.Threading.Tasks")
            ;
    }

    /// <summary>
    /// Detects the blocking <c>GetAwaiter().GetResult()</c> shape. The awaitable
    /// pattern names a parameterless <c>GetResult()</c> on the awaiter type, and
    /// that call is the blocking read of the awaited value.
    /// </summary>
    protected static bool IsAwaiterGetResult(IMethodSymbol targetMethod)
    {
        // Cheap name filter before the symbol-shape checks.
        if (targetMethod.Name is not nameof(TaskAwaiter.GetResult))
        {
            return false;
        }

        var awaiterTypeInfo = AwaitableTypeHelpers.GetAwaiterTypeInfo(targetMethod.ContainingType);
        return awaiterTypeInfo is not null
            && awaiterTypeInfo.GetResultMethod.Equals(targetMethod, SymbolEqualityComparer.Default);
    }

    /// <summary>
    /// A <c>Result</c> property read blocks when the receiver is an awaitable
    /// value (<c>Task&lt;T&gt;</c>, <c>ValueTask&lt;T&gt;</c> or a custom
    /// awaitable) and the read is not a conditional-access instance.
    /// </summary>
    protected static bool IsBlockingResultProperty(IPropertyReferenceOperation propertyReference)
    {
        return propertyReference.Property.Name is nameof(Task<int>.Result)
            && propertyReference.Instance is { } instance
            && instance is not IConditionalAccessInstanceOperation
            && IsAwaitableType(instance.Type);
    }

    protected static bool IsAwaitableType(ITypeSymbol? type)
    {
        return type is INamedTypeSymbol namedType
            && AwaitableTypeHelpers.GetAwaitableTypeInfo(namedType) is not null;
    }

    /// <summary>
    /// A blocking read is only reported where the surrounding method can await:
    /// it is already <c>async</c>, or its declared return type is awaitable so
    /// the fix can convert it. A plain synchronous method that returns a value
    /// stays outside the rule.
    /// </summary>
    protected static bool IsInAwaitableContext(
        SemanticModel? semanticModel,
        SyntaxNode node,
        CancellationToken cancellationToken)
    {
        if (node.IsInAsyncContext())
        {
            return true;
        }

        if (semanticModel is null)
        {
            return false;
        }

        var declaration = node.GetContainingDeclaration();
        if (declaration is null)
        {
            return false;
        }

        return semanticModel.GetDeclaredSymbol(declaration, cancellationToken) is IMethodSymbol method
            && IsAwaitableType(method.ReturnType);
    }
}

