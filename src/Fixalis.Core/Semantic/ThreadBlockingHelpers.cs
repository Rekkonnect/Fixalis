// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities.General;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Operations;

namespace Fixalis.Core.Semantic;

public static class ThreadBlockingHelpers
{
    public static bool IsBlocking(
        IOperation? operation,
        CancellationToken cancellationToken)
    {
        var compilation = operation?.SemanticModel?.Compilation;
        if (compilation is null)
        {
            return false;
        }

        var context = new SemanticContext(compilation);
        return context.IsBlocking(operation, cancellationToken);
    }

    private static bool IsThreadingRelatedMethod(IMethodSymbol method)
    {
        return method.ContainingType
            .IsAny(
                IsParallelClass,
                IsLockClass,
                IsMonitorClass
                );
    }

    private static bool IsAwaiterGetResult(IMethodSymbol targetMethod)
    {
        var typeInfo = AwaitableTypeHelpers.GetAwaiterTypeInfo(targetMethod.ContainingType);
        if (typeInfo is null)
        {
            return false;
        }

        return typeInfo.GetResultMethod.Equals(targetMethod, SymbolEqualityComparer.Default);
    }

    private static bool IsParallelQueryConsumptionInvocation(IInvocationOperation invocation)
    {
        // This cannot be converted to a simple check of the method being invoked,
        // since the consumption involves downcasting to an enumerable, which triggers
        // the consumption of the query via enumeration
        var targetMethod = invocation.TargetMethod;
        if (KnownSpecialSymbols.IsBaseObjectInstanceMethod(targetMethod))
        {
            return false;
        }

        var target = invocation.TargetForInvocation();
        var conversionSourceTarget = ConversionSourceOrOperation(target);
        var isParallelQueryOperationContainingClass =
            IsParallelQueryClass(conversionSourceTarget?.Type);
        if (!isParallelQueryOperationContainingClass)
        {
            return false;
        }

        return !IsParallelQueryClass(targetMethod.ReturnType);

        static IOperation? ConversionSourceOrOperation(IOperation? operation)
        {
            if (operation is null)
            {
                return null;
            }

            if (operation is IConversionOperation conversion)
            {
                return ConversionSourceOrOperation(conversion.Operand);
            }

            return operation;
        }
    }

    private static bool IsBlockingThreadMethod(IMethodSymbol method)
    {
        var hasThreadContainingType = IsThreadClass(method.ContainingType);
        var hasThreadReceiverType = IsThreadClass(method.ReceiverType);
        if (hasThreadContainingType)
        {
            if (hasThreadReceiverType)
            {
                if (method.Name is nameof(Thread.Join))
                {
                    return true;
                }
            }

            switch (method.Name)
            {
                case nameof(Thread.SpinWait):
                case nameof(Thread.Yield):
                    return true;
            }
        }

        return false;
    }

    private static bool IsBlockingTaskMethod(IMethodSymbol method)
    {
        var hasTaskContainingType = IsTaskClass(method.ContainingType);
        var hasTaskReceiverType = IsTaskClass(method.ReceiverType);
        if (hasTaskContainingType)
        {
            if (hasTaskReceiverType)
            {
                switch (method.Name)
                {
                    case nameof(Task.WaitAll):
                    case nameof(Task.WaitAny):
                        return true;
                }
            }

            switch (method.Name)
            {
                case nameof(Task.Wait):
                case nameof(Task.RunSynchronously):
                    return true;
            }
        }

        return false;
    }

    private static bool IsBlockingSemaphoreSlimMethod(IMethodSymbol method)
    {
        var hasSemaphoreSlimContainingType = IsSemaphoreSlimClass(method.ContainingType);
        var hasSemaphoreSlimReceiverType = IsSemaphoreSlimClass(method.ReceiverType);
        if (hasSemaphoreSlimContainingType)
        {
            if (hasSemaphoreSlimReceiverType)
            {
                if (method.Name is nameof(SemaphoreSlim.Wait))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsBlockingWaitHandleMethod(IMethodSymbol method)
    {
        var hasSemaphoreSlimContainingType = IsWaitHandleClass(method.ContainingType);
        var hasSemaphoreSlimReceiverType = IsWaitHandleClass(method.ReceiverType);
        if (hasSemaphoreSlimContainingType)
        {
            if (hasSemaphoreSlimReceiverType)
            {
                if (method.Name is nameof(WaitHandle.WaitOne))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsBlockingTaskProperty(IPropertySymbol property)
    {
        var hasTaskContainingType = IsTaskClass(property.ContainingType);
        if (hasTaskContainingType)
        {
            switch (property.Name)
            {
                case nameof(Task<int>.Result):
                    return true;
            }
        }

        return false;
    }

    private static NodeWithSemanticModel GetDeclaringNodeWithModel(
        ISymbol method,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken)
    {
        // Without a semantic model it's hard to tell anything
        if (semanticModel is null)
        {
            return default;
        }

        var location = method.DeclaringSyntaxReferences.FirstOrDefault();
        if (location is null)
        {
            return default;
        }

        var node = location.GetSyntax(cancellationToken);
        if (node is null)
        {
            return default;
        }

        var nextModel = semanticModel.GetSemanticModelForNode(node);
        return new(node, nextModel);
    }

    private static bool IsParallelClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemThreadingTasksParallel.Matches(type);
    }

    private static bool IsMonitorClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemThreadingMonitor.Matches(type);
    }

    private static bool IsLockClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemThreadingLock.Matches(type);
    }

    private static bool IsTaskClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemThreadingTasksTask.MatchesThisOrAnyBase(type);
    }

    private static bool IsThreadClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemThreadingThread.Matches(type);
    }

    private static bool IsSemaphoreSlimClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemThreadingSemaphoreSlim.Matches(type);
    }

    private static bool IsWaitHandleClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemThreadingWaitHandle.MatchesThisOrAnyBase(type);
    }

    private static bool IsParallelQueryClass(ITypeSymbol? type)
    {
        return KnownSymbolNameMatches.SystemLinqParallelQuery.MatchesThisOrAnyBase(type);
    }

    private sealed class SemanticContext(Compilation parentCompilation)
    {
        private readonly Compilation _parentCompilation = parentCompilation;
        private readonly Dictionary<ISymbol, bool?> _userDefinedStaticCache
            = new(SymbolEqualityComparer.Default);

        public bool IsBlocking(
            IOperation? operation,
            CancellationToken cancellationToken)
        {
            return operation switch
            {
                IConditionalAccessInstanceOperation conditionalAccessInstance
                    => IsBlocking(
                        conditionalAccessInstance.Instance(),
                        cancellationToken),

                IConversionOperation conversion
                    => IsBlocking(
                        conversion.Operand,
                        cancellationToken),

                IConditionalOperation conditional
                    => IsBlockingConditional(
                        conditional,
                        cancellationToken),

                ISwitchExpressionOperation switchExpression
                    => IsBlockingSwitchExpression(
                        switchExpression,
                        cancellationToken),

                IPropertyReferenceOperation propertyReference
                    => IsBlockingPropertyReference(
                        propertyReference,
                        cancellationToken),

                ILocalReferenceOperation localReference
                    => IsBlockingLocalReference(
                        localReference,
                        cancellationToken),

                IInvocationOperation invocation
                    => IsBlockingInvocation(
                        invocation,
                        cancellationToken),

                IDelegateCreationOperation delegateCreation
                    => IsBlocking(
                        delegateCreation.Target,
                        cancellationToken),

                IAnonymousFunctionOperation anonymousFunction
                    => IsBlockingAnonymousFunction(
                        anonymousFunction,
                        cancellationToken),

                _ => false,
            };
        }

        private bool IsBlockingAnonymousFunction(
            IAnonymousFunctionOperation anonymousFunction,
            CancellationToken cancellationToken)
        {
            var symbol = anonymousFunction.Symbol;
            return IsBlockingMethod(symbol, anonymousFunction.SemanticModel, cancellationToken);
        }

        private bool IsBlockingConditional(
            IConditionalOperation conditional,
            CancellationToken cancellationToken)
        {
            return IsBlocking(conditional.WhenTrue, cancellationToken)
                || IsBlocking(conditional.WhenFalse, cancellationToken)
                ;
        }

        private bool IsBlockingSwitchExpression(
            ISwitchExpressionOperation switchExpression,
            CancellationToken cancellationToken)
        {
            return switchExpression.Arms
                .Any(arm => IsBlocking(arm, cancellationToken));
        }

        private bool IsBlockingLocalReference(
            ILocalReferenceOperation localReference,
            CancellationToken cancellationToken)
        {
            return IsBlockingAssignableSymbol(localReference, cancellationToken);
        }

        // This is troublesome, what if we use a potentially blocking event?
        // Or a field, or a parameter being assigned to some blocking delegate
        // This can be expanded quite a lot, but the good thing is the mechanism
        // stays the same, except for non-private symbols that are accessible
        // outside the quickly visible scope
        private bool IsBlockingAssignableSymbol(
            ILocalReferenceOperation localReference,
            CancellationToken cancellationToken)
        {
            var local = localReference.Local;
            if (_userDefinedStaticCache.TryGetValue(local, out var result)
                && result is not null)
            {
                return result.Value;
            }

            _userDefinedStaticCache[local] = null;
            var isBlocking = CalculateBlockingAssignableSymbol(localReference, local, cancellationToken);
            _userDefinedStaticCache[local] = isBlocking;
            return isBlocking;
        }

        private bool CalculateBlockingAssignableSymbol(
            ILocalReferenceOperation localReference,
            ILocalSymbol local,
            CancellationToken cancellationToken)
        {
            
            var declaringSyntax = local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax();

            var operation = localReference.FurthestAncestorOfType<IBlockOperation>();
            if (operation is null)
            {
                return false;
            }

            return operation.Descendants()
                .OfAnyType<IOperation,
                    ISymbolInitializerOperation,
                    IAssignmentOperation,
                    IVariableDeclaratorOperation>()
                .Where(s => SymbolEqualityComparer.Default.Equals(s.TargetSymbol(), local))
                .Any(s => IsBlocking(s.Value(), cancellationToken))
                ;
        }

        private bool IsBlockingInvocation(
            IInvocationOperation invocation,
            CancellationToken cancellationToken)
        {
            if (IsParallelQueryConsumptionInvocation(invocation))
            {
                return true;
            }

            if (invocation.TargetMethod is { MethodKind: MethodKind.DelegateInvoke })
            {
                return IsBlocking(invocation.Instance, cancellationToken);
            }

            var targetMethod = invocation.TargetMethod;
            return IsBlockingMethod(targetMethod, invocation.SemanticModel, cancellationToken);
        }

        private bool IsBlockingMethod(
            IMethodSymbol method,
            SemanticModel? semanticModel,
            CancellationToken cancellationToken)
        {
            if (IsBlockingThreadMethod(method))
            {
                return true;
            }

            if (IsBlockingTaskMethod(method))
            {
                return true;
            }

            if (IsBlockingSemaphoreSlimMethod(method))
            {
                return true;
            }

            if (IsBlockingWaitHandleMethod(method))
            {
                return true;
            }

            if (IsAwaiterGetResult(method))
            {
                return true;
            }

            if (IsThreadingRelatedMethod(method))
            {
                return true;
            }

            return IsUserDefinedBlockingSymbol(method, semanticModel, cancellationToken);
        }

        private bool IsBlockingPropertyReference(
            IPropertyReferenceOperation propertyReference,
            CancellationToken cancellationToken)
        {
            var property = propertyReference.Property;
            return IsBlockingProperty(property, propertyReference.SemanticModel, cancellationToken);
        }

        private bool IsBlockingProperty(
            IPropertySymbol property,
            SemanticModel? semanticModel,
            CancellationToken cancellationToken)
        {
            if (IsBlockingTaskProperty(property))
            {
                return true;
            }

            if (IsUserDefinedBlockingSymbol(property, semanticModel, cancellationToken))
            {
                return true;
            }

            return false;
        }

        private bool BelongsToAnalyzedAssembly(ISymbol method)
        {
            return SymbolEqualityComparer.Default.Equals(
                method.ContainingAssembly,
                _parentCompilation.Assembly);
        }

        private bool IsUserDefinedBlockingSymbol(
            ISymbol symbol,
            SemanticModel? semanticModel,
            CancellationToken cancellationToken)
        {
            if (!BelongsToAnalyzedAssembly(symbol))
            {
                return false;
            }

            if (_userDefinedStaticCache.TryGetValue(symbol, out var result))
            {
                // If the result is not yet computed, we assume a cyclic recursion
                // which means that by now we should have triggered a blocking symbol
                // This will pre-emptively assume that no further operations include
                // blocking symbols, but will correctly discover them further down
                // the calculation path and transitively apply that result
                return result ?? false;
            }

            _userDefinedStaticCache[symbol] = null;
            var calculatedResult = CalculateIsUserDefinedBlockingSymbol(
                symbol, semanticModel, cancellationToken);
            _userDefinedStaticCache[symbol] = calculatedResult;
            return calculatedResult;
        }

        private bool CalculateIsUserDefinedBlockingSymbol(
            ISymbol symbol,
            SemanticModel? semanticModel,
            CancellationToken cancellationToken)
        {
            var (node, nextModel) = GetDeclaringNodeWithModel(
                symbol, semanticModel, cancellationToken);

            if (node is null || nextModel is null)
            {
                return false;
            }

            var operations = nextModel.GetRootOperations(node, cancellationToken)
                .SelectMany(s => s.DescendantsAndSelf());
            foreach (var operation in operations)
            {
                var isBlocking = IsBlocking(operation, cancellationToken);
                if (isBlocking)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

