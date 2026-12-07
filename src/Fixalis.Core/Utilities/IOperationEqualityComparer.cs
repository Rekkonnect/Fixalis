// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities.General;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace Fixalis.Core.Utilities;

public sealed class IOperationSemanticEqualityComparer
    : IEqualityComparer<IOperation?>, ISharedInstance
{
    public bool Equals(IOperation? x, IOperation? y)
    {
        return OperationSemanticEqualityComparer.Shared.Visit(x, y);
    }

    public int GetHashCode(IOperation? obj)
    {
        return SemanticHashCode(obj);
    }

    private static int SemanticHashCode(IOperation? x)
    {
        if (x is null)
        {
            return -1;
        }

        return HashCode.Combine(
            x.Kind,
            x.ChildOperations.Count,
            SemanticHashCode(x.Type));
    }

    private static int SemanticHashCode(ITypeSymbol? x)
    {
        if (x is null)
        {
            return -1;
        }

        return HashCode.Combine(
            x.TypeKind,
            x.SpecialType,
            x.Name,
            x.Arity,
            x.AllInterfaces.Length);
    }

    /// <summary>
    /// Unimplemented operation kinds imply falling back to the default behavior
    /// iterating through all child operations.
    /// </summary>
    private sealed class OperationSemanticEqualityComparer
        : OperationVisitor<IOperation?, bool>, ISharedInstance
    {
        public override bool Visit(IOperation? operation, IOperation? argument)
        {
            var x = operation;
            var y = argument;

            if (ReferenceEquals(x, y))
            {
                return true;
            }

            // Both cannot be null simultaneously as captured by ReferenceEquals above
            if (x is null || y is null)
            {
                return false;
            }

            var basicChecks = x.Kind == y.Kind
                && x.Language == y.Language
                // Disregard nullability checks here, because they might miss some
                // edge cases with variable nullability options across files
                // The actual semantic equality will be compared on a per-kind
                // basis anyway, and this basic check here is only meant to act
                // as a gateway for the most common inequality scenaria, so a false
                // positive of equal types here won't harm
                && SymbolSignatureEqualityComparer.Default.Visit(x.Type, y.Type)
                ;

            if (!basicChecks)
            {
                return false;
            }

            return base.Visit(operation, argument);
        }

        public override bool VisitAnonymousFunction(IAnonymousFunctionOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Symbol, other.Symbol)
                && Visit(operation.Body, other.Body)
                ;
        }

        public override bool VisitAnonymousObjectCreation(IAnonymousObjectCreationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Type, other.Type)
                && VisitMany(operation.Initializers, other.Initializers)
                ;
        }

        public override bool VisitArgument(IArgumentOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Parameter, other.Parameter)
                && Visit(operation.Value, other.Value)
                ;
        }

        public override bool VisitArrayCreation(IArrayCreationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Type, other.Type)
                && Visit(operation.Initializer, other.Initializer)
                ;
        }

        public override bool VisitArrayElementReference(IArrayElementReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.ArrayReference, other.ArrayReference)
                && VisitMany(operation.Indices, other.Indices)
                ;
        }

        public override bool VisitArrayInitializer(IArrayInitializerOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Type, other.Type)
                && VisitMany(operation.ElementValues, other.ElementValues)
                ;
        }

        public override bool VisitBinaryOperator(IBinaryOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.OperatorKind == other.OperatorKind
                && operation.IsLifted == other.IsLifted
                && operation.IsChecked == other.IsChecked
                && operation.IsCompareText == other.IsCompareText
                && SymbolEqualityComparer.Default.Equals(
                    operation.OperatorMethod, other.OperatorMethod)
                && Visit(operation.LeftOperand, other.LeftOperand)
                && Visit(operation.RightOperand, other.RightOperand)
                ;
        }

        public override bool VisitBinaryPattern(IBinaryPatternOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.OperatorKind == other.OperatorKind
                && Visit(operation.LeftPattern, other.LeftPattern)
                && Visit(operation.RightPattern, other.RightPattern)
                ;
        }

        public override bool VisitBranch(IBranchOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.BranchKind == other.BranchKind
                && SymbolSignatureEqualityComparer.Default.Visit(operation.Target, other.Target)
                ;
        }

        public override bool VisitCatchClause(ICatchClauseOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(
                    operation.ExceptionDeclarationOrExpression,
                    other.ExceptionDeclarationOrExpression)
                && Visit(operation.Filter, other.Filter)
                ;
        }

        public override bool VisitCollectionExpression(ICollectionExpressionOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                    operation.ConstructMethod, other.ConstructMethod)
                && VisitMany(operation.Elements, other.Elements)
                ;
        }

        public override bool VisitCompoundAssignment(ICompoundAssignmentOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.OperatorKind == other.OperatorKind
                && operation.IsLifted == other.IsLifted
                && operation.IsChecked == other.IsChecked
                && SymbolEqualityComparer.Default.Equals(
                    operation.OperatorMethod, other.OperatorMethod)
                && Visit(operation.Target, other.Target)
                && Visit(operation.Value, other.Value)
                ;
        }

        public override bool VisitConditional(IConditionalOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsRef == other.IsRef
                && Visit(operation.Condition, other.Condition)
                && Visit(operation.WhenTrue, other.WhenTrue)
                && Visit(operation.WhenFalse, other.WhenFalse)
                ;
        }

        public override bool VisitConstructorBodyOperation(IConstructorBodyOperation operation, IOperation? argument)
        {
            // Constructor bodies have no discrepancies that we care about
            return true;
        }

        public override bool VisitConversion(IConversionOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsTryCast == other.IsTryCast
                && operation.IsChecked == other.IsChecked
                && operation.Conversion.Equals(other.Conversion, SymbolEqualityComparer.Default)
                && Visit(operation.Operand, other.Operand)
                ;
        }

        public override bool VisitDeclarationPattern(IDeclarationPatternOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                operation.DeclaredSymbol, other.DeclaredSymbol);
        }

        public override bool VisitDiscardOperation(IDiscardOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                operation.DiscardSymbol, other.DiscardSymbol);
        }

        public override bool VisitDynamicIndexerAccess(IDynamicIndexerAccessOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.Operation, other.Operation)
                && VisitMany(operation.Arguments, other.Arguments)
                ;
        }

        public override bool VisitDynamicInvocation(IDynamicInvocationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.Operation, other.Operation)
                && VisitMany(operation.Arguments, other.Arguments)
                ;
        }

        public override bool VisitDynamicMemberReference(IDynamicMemberReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.MemberName == other.MemberName
                && Visit(operation.Instance, other.Instance)
                && SymbolSignatureEqualityComparer.Default.VisitMany(operation.TypeArguments, other.TypeArguments)
                ;
        }

        public override bool VisitDynamicObjectCreation(IDynamicObjectCreationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.Initializer, other.Initializer)
                && VisitMany(operation.Arguments, other.Arguments)
                ;
        }

        public override bool VisitEventAssignment(IEventAssignmentOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.Adds == other.Adds
                && Visit(operation.EventReference, other.EventReference)
                && Visit(operation.HandlerValue, other.HandlerValue)
                ;
        }

        public override bool VisitEventReference(IEventReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                operation.Event, other.Event);
        }

        public override bool VisitFieldInitializer(IFieldInitializerOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.VisitMany(
                operation.InitializedFields, other.InitializedFields);
        }

        public override bool VisitFieldReference(IFieldReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                operation.Field, other.Field);
        }

        public override bool VisitForEachLoop(IForEachLoopOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsAsynchronous == other.IsAsynchronous
                && Visit(operation.LoopControlVariable, other.LoopControlVariable)
                && Visit(operation.Collection, other.Collection)
                && VisitMany(operation.NextVariables, other.NextVariables)
                ;
        }

        public override bool VisitForLoop(IForLoopOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.VisitMany(
                    operation.ConditionLocals, other.ConditionLocals)
                && Visit(operation.Condition, other.Condition)
                && VisitMany(operation.Before, other.Before)
                && VisitMany(operation.AtLoopBottom, other.AtLoopBottom)
                ;
        }

        public override bool VisitForToLoop(IForToLoopOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsChecked == other.IsChecked
                && Visit(operation.LoopControlVariable, other.LoopControlVariable)
                && Visit(operation.InitialValue, other.InitialValue)
                && Visit(operation.LimitValue, other.LimitValue)
                && Visit(operation.StepValue, other.StepValue)
                && VisitMany(operation.NextVariables, other.NextVariables)
                ;
        }

        public override bool VisitImplicitIndexerReference(IImplicitIndexerReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                    operation.LengthSymbol, other.LengthSymbol)
                && SymbolSignatureEqualityComparer.Default.Visit(
                    operation.IndexerSymbol, other.IndexerSymbol)
                && Visit(operation.Instance, other.Instance)
                && Visit(operation.Argument, other.Argument)
                ;
        }

        public override bool VisitIncrementOrDecrement(IIncrementOrDecrementOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsPostfix == other.IsPostfix
                && operation.IsLifted == other.IsLifted
                && operation.IsChecked == other.IsChecked
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.OperatorMethod, other.OperatorMethod)
                && Visit(operation.Target, other.Target)
                ;
        }

        public override bool VisitInstanceReference(IInstanceReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.ReferenceKind == other.ReferenceKind;
        }

        public override bool VisitInterpolatedStringHandlerArgumentPlaceholder(IInterpolatedStringHandlerArgumentPlaceholderOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.ArgumentIndex == other.ArgumentIndex
                && operation.PlaceholderKind == other.PlaceholderKind;
        }

        public override bool VisitInterpolatedStringHandlerCreation(IInterpolatedStringHandlerCreationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.HandlerCreationHasSuccessParameter == other.HandlerCreationHasSuccessParameter
                && operation.HandlerAppendCallsReturnBool == other.HandlerAppendCallsReturnBool
                && Visit(operation.HandlerCreation, other.HandlerCreation)
                && Visit(operation.Content, other.Content)
                ;
        }

        public override bool VisitInvalid(IInvalidOperation operation, IOperation? argument)
        {
            // Invalid operations are invalid, and thus must be considered as unique always
            // Even if syntactically they may match, the context and possible binding results
            // may differ, so the safest option is ignoring them all
            return false;
        }

        public override bool VisitInvocation(IInvocationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsVirtual == other.IsVirtual
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.TargetMethod, other.TargetMethod)
                && VisitMany(operation.Arguments, other.Arguments)
                && Visit(operation.Instance, other.Instance)
                ;
        }

        public override bool VisitIsType(IIsTypeOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsNegated == other.IsNegated
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.TypeOperand, other.TypeOperand)
                && Visit(operation.ValueOperand, other.ValueOperand)
                ;
        }

        public override bool VisitLabeled(ILabeledOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Label, other.Label)
                && Visit(operation.Operation, other.Operation);
        }

        public override bool VisitListPattern(IListPatternOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                    operation.LengthSymbol, other.LengthSymbol)
                && SymbolSignatureEqualityComparer.Default.Visit(
                    operation.IndexerSymbol, other.IndexerSymbol)
                && SymbolSignatureEqualityComparer.Default.Visit(
                    operation.DeclaredSymbol, other.DeclaredSymbol)
                && VisitMany(operation.Patterns, other.Patterns)
                ;
        }

        public override bool VisitLiteral(ILiteralOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.ConstantValue == other.ConstantValue;
        }

        public override bool VisitLocalFunction(ILocalFunctionOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Symbol, other.Symbol)
                && Visit(operation.Body, other.Body)
                ;
        }

        public override bool VisitLocalReference(ILocalReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsDeclaration == other.IsDeclaration
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.Local, other.Local);
        }

        public override bool VisitLock(ILockOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.LockedValue, other.LockedValue);
        }

        public override bool VisitMethodBodyOperation(IMethodBodyOperation operation, IOperation? argument)
        {
            // Method bodies have no discrepancies that we care about
            return true;
        }

        public override bool VisitMethodReference(IMethodReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsVirtual == other.IsVirtual
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.Method, other.Method);
        }

        public override bool VisitObjectCreation(IObjectCreationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.Constructor, other.Constructor)
                && Visit(operation.Initializer, other.Initializer)
                && VisitMany(operation.Arguments, other.Arguments)
                ;
        }

        public override bool VisitParameterInitializer(IParameterInitializerOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.Parameter, other.Parameter)
                && Visit(operation.Value, other.Value)
                ;
        }

        public override bool VisitParameterReference(IParameterReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                operation.Parameter, other.Parameter);
        }

        public override bool VisitPatternCaseClause(IPatternCaseClauseOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.CaseKind == other.CaseKind
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.Label, other.Label)
                && Visit(operation.Pattern, other.Pattern)
                && Visit(operation.Guard, other.Guard)
                ;
        }

        public override bool VisitPropertyInitializer(IPropertyInitializerOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.VisitMany(
                operation.InitializedProperties, other.InitializedProperties);
        }

        public override bool VisitPropertyReference(IPropertyReferenceOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.Property, other.Property)
                && VisitMany(operation.Arguments, other.Arguments)
                ;
        }

        public override bool VisitRangeOperation(IRangeOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.Method, other.Method)
                && operation.IsLifted == other.IsLifted
                && Visit(operation.LeftOperand, other.LeftOperand)
                && Visit(operation.RightOperand, other.RightOperand)
                ;
        }

        public override bool VisitRecursivePattern(IRecursivePatternOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.MatchedType, other.MatchedType)
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.DeconstructSymbol, other.DeconstructSymbol)
                && SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                    operation.DeclaredSymbol, other.DeclaredSymbol)
                && VisitMany(operation.DeconstructionSubpatterns, other.DeconstructionSubpatterns)
                && VisitMany(operation.PropertySubpatterns, other.PropertySubpatterns)
                ;
        }

        public override bool VisitReDim(IReDimOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.Preserve == other.Preserve
                && VisitMany(operation.Clauses, other.Clauses)
                ;
        }

        public override bool VisitReDimClause(IReDimClauseOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.Operand, other.Operand)
                && VisitMany(operation.DimensionSizes, other.DimensionSizes)
                ;
        }

        public override bool VisitRelationalCaseClause(IRelationalCaseClauseOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.Relation == other.Relation
                && Visit(operation.Value, other.Value)
                ;
        }

        public override bool VisitRelationalPattern(IRelationalPatternOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.OperatorKind == other.OperatorKind
                && Visit(operation.Value, other.Value)
                ;
        }

        public override bool VisitSimpleAssignment(ISimpleAssignmentOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsRef == other.IsRef
                && VisitAssignment(operation, other);
        }

        public override bool VisitSingleValueCaseClause(ISingleValueCaseClauseOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.CaseKind == other.CaseKind
                && SymbolSignatureEqualityComparer.Default.Visit(
                    operation.Label, other.Label)
                && Visit(operation.Value, other.Value)
                ;
        }

        public override bool VisitSizeOf(ISizeOfOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                operation.TypeOperand, other.TypeOperand);
        }

        public override bool VisitSlicePattern(ISlicePatternOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                    operation.SliceSymbol, other.SliceSymbol)
                && Visit(operation.Pattern, other.Pattern)
                ;
        }

        public override bool VisitSpread(ISpreadOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                    operation.ElementType, other.ElementType)
                && operation.ElementConversion.Equals(
                    other.ElementConversion, SymbolEqualityComparer.Default)
                && Visit(operation.Operand, other.Operand)
                ;
        }

        public override bool VisitSwitch(ISwitchOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.Value, other.Value)
                && VisitMany(operation.Cases, other.Cases)
                ;
        }

        public override bool VisitSwitchCase(ISwitchCaseOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return VisitMany(operation.Clauses, other.Clauses);
        }

        public override bool VisitSwitchExpression(ISwitchExpressionOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsExhaustive == other.IsExhaustive
                && Visit(operation.Value, other.Value)
                && VisitMany(operation.Arms, other.Arms)
                ;
        }

        public override bool VisitSwitchExpressionArm(ISwitchExpressionArmOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.Pattern, other.Pattern)
                && Visit(operation.Guard, other.Guard)
                && Visit(operation.Value, other.Value)
                ;
        }

        public override bool VisitTry(ITryOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return Visit(operation.Finally, other.Finally)
                && VisitMany(operation.Catches, other.Catches)
                ;
        }

        public override bool VisitTupleBinaryOperator(ITupleBinaryOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.OperatorKind == other.OperatorKind
                && Visit(operation.LeftOperand, other.LeftOperand)
                && Visit(operation.RightOperand, other.RightOperand)
                ;
        }

        public override bool VisitTypeOf(ITypeOfOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                operation.TypeOperand, other.TypeOperand);
        }

        public override bool VisitTypePattern(ITypePatternOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.IncludeNullability.Visit(
                operation.MatchedType, other.MatchedType);
        }

        public override bool VisitUnaryOperator(IUnaryOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.OperatorKind == other.OperatorKind
                && operation.IsLifted == other.IsLifted
                && operation.IsChecked == other.IsChecked
                && SymbolEqualityComparer.Default.Equals(
                    operation.OperatorMethod, other.OperatorMethod)
                && Visit(operation.Operand, other.Operand)
                ;
        }

        public override bool VisitUsing(IUsingOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsAsynchronous == other.IsAsynchronous
                && Visit(operation.Resources, other.Resources)
                ;
        }

        public override bool VisitUsingDeclaration(IUsingDeclarationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.IsAsynchronous == other.IsAsynchronous
                && Visit(operation.DeclarationGroup, other.DeclarationGroup)
                ;
        }

        public override bool VisitUtf8String(IUtf8StringOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.Value == other.Value;
        }

        public override bool VisitVariableDeclaration(IVariableDeclarationOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return VisitMany(operation.Declarators, other.Declarators)
                && Visit(operation.Initializer, other.Initializer)
                ;
        }

        public override bool VisitVariableDeclarator(IVariableDeclaratorOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(
                    operation.Symbol, other.Symbol)
                && Visit(operation.Initializer, other.Initializer)
                ;
        }

        public override bool VisitVariableInitializer(IVariableInitializerOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return SymbolSignatureEqualityComparer.Default.Visit(operation.Type, other.Type)
                ;
        }

        public override bool VisitWhileLoop(IWhileLoopOperation operation, IOperation? argument)
        {
            var other = UpcastAssert(operation, argument);
            return operation.ConditionIsTop == other.ConditionIsTop
                && operation.ConditionIsUntil == other.ConditionIsUntil
                && Visit(operation.Condition, other.Condition)
                ;
        }

        // The default visit will handle most operation types that simply structurally wrap operations
        // The main rule is those operations will contain other operations for properties, without
        // any additional properties of other types, like int, bool, etc.
        // To avoid hard-coding each operation's property accessing, we simply rely on ChildOperations
        // which should bring the most up-to-date operations, also tackling breaking API changes like
        // renames, deletions, obsoletions, etc.
        public override bool DefaultVisit(IOperation operation, IOperation? argument)
        {
            FixalisAssert.NotNull(argument, "Visit must have checked that the argument is not null");
            return VisitMany(operation.ChildOperations, argument.ChildOperations);
        }

        public bool VisitMany(
            IReadOnlyCollection<IOperation> thisChildren,
            IReadOnlyCollection<IOperation> otherChildren)
        {
            if (thisChildren.Count != otherChildren.Count)
            {
                return false;
            }

            foreach (var (thisChild, otherChild) in thisChildren.Zip(otherChildren))
            {
                var equal = Visit(thisChild, otherChild);
                if (!equal)
                {
                    return false;
                }
            }

            // Assume that we have correctly handled the operation's properties
            return true;
        }

        private bool VisitAssignment(IAssignmentOperation x, IAssignmentOperation y)
        {
            return Visit(x.Target, y.Target)
                && Visit(x.Value, y.Value);
        }

        private static TOperation UpcastAssert<TOperation>(TOperation operation, IOperation? argument)
            where TOperation : IOperation
        {
            return FixalisAssert.OfType<TOperation>(argument);
        }
    }

    /// <summary>
    /// Symbols are compared for equality based on their semantic signature, which involves
    /// the symbol's name, kind, accessibility, type and per-symbol details.
    /// Symbols that are always considered equal:
    /// <see cref="IDynamicTypeSymbol"/>.
    /// </summary>
    private sealed class SymbolSignatureEqualityComparer(SymbolEqualityComparer typeEqualityComparer)
        : SymbolVisitor<ISymbol?, bool>
    {
        public static readonly SymbolSignatureEqualityComparer Default
            = new(SymbolEqualityComparer.Default);

        public static readonly SymbolSignatureEqualityComparer IncludeNullability
            = new(SymbolEqualityComparer.IncludeNullability);

        protected override bool DefaultResult => false;

        public override bool Visit(ISymbol? symbol, ISymbol? argument)
        {
            if (ReferenceEquals(symbol, argument))
            {
                return true;
            }

            if (symbol is null && argument is null)
            {
                return true;
            }

            if (symbol is null || argument is null)
            {
                return false;
            }

            var basicCheck = symbol.Name == argument.Name
                && symbol.Kind == argument.Kind
                && symbol.IsVirtual == argument.IsVirtual
                && symbol.IsSealed == argument.IsSealed
                && symbol.IsOverride == argument.IsOverride
                && symbol.IsStatic == argument.IsStatic
                && symbol.IsExtern == argument.IsExtern
                && symbol.IsAbstract == argument.IsAbstract
                && symbol.DeclaredAccessibility == argument.DeclaredAccessibility
                ;

            if (!basicCheck)
            {
                return false;
            }

            return base.Visit(symbol, argument);
        }

        // All the visit implementations must ignore the Name and Kind checks,
        // upcast the argument to the target symbol type using UpcastAssert and
        // provide only signature-relevant checks, ignoring bodies, constant values
        // or documentation

        public override bool VisitAlias(IAliasSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return Visit(symbol.Target, other.Target);
        }

        public override bool VisitArrayType(IArrayTypeSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.Rank == other.Rank
                && symbol.Sizes.SequenceEqual(other.Sizes)
                && symbol.LowerBounds.SequenceEqual(other.LowerBounds)
                && Visit(symbol.ElementType, other.ElementType)
                ;
        }

        public override bool VisitAssembly(IAssemblySymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return other.Identity.Equals(other.Identity);
        }

        public override bool VisitDiscard(IDiscardSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return Visit(symbol.Type, other.Type);
        }

        public override bool VisitDynamicType(IDynamicTypeSymbol symbol, ISymbol? argument)
        {
            return true;
        }

        public override bool VisitEvent(IEventSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.IsWindowsRuntimeEvent == other.IsWindowsRuntimeEvent
                && Visit(symbol.Type, other.Type)
                ;
        }

        public override bool VisitField(IFieldSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.IsExplicitlyNamedTupleElement == other.IsExplicitlyNamedTupleElement
                && symbol.RefKind == other.RefKind
                && symbol.IsConst == other.IsConst
                && Visit(symbol.Type, other.Type)
                ;
        }

        public override bool VisitFunctionPointerType(IFunctionPointerTypeSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return Visit(symbol.Signature, other.Signature);
        }

        public override bool VisitLabel(ILabelSymbol symbol, ISymbol? argument)
        {
            return true;
        }

        public override bool VisitLocal(ILocalSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.RefKind == other.RefKind
                && Visit(symbol.Type, other.Type)
                ;
        }

        public override bool VisitMethod(IMethodSymbol symbol, ISymbol? argument)
        {
            // Ignore the (ref / return) custom modifiers for now
            var other = UpcastAssert(symbol, argument);
            return symbol.RefKind == other.RefKind
                && symbol.Arity == other.Arity
                && Visit(symbol.ReturnType, other.ReturnType)
                && VisitMany(symbol.TypeParameters, other.TypeParameters)
                && VisitMany(symbol.Parameters, other.Parameters)
                ;
        }

        public override bool VisitModule(IModuleSymbol symbol, ISymbol? argument)
        {
            return true;
        }

        public override bool VisitNamedType(INamedTypeSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.IsFileLocal == other.IsFileLocal
                && symbol.Equals(other, typeEqualityComparer);
        }

        public override bool VisitNamespace(INamespaceSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return Visit(symbol.ContainingNamespace, other.ContainingNamespace);
        }

        public override bool VisitParameter(IParameterSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.RefKind == other.RefKind
                && symbol.ScopedKind == other.ScopedKind
                && Visit(symbol.Type, other.Type);
        }

        public override bool VisitPointerType(IPointerTypeSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return Visit(symbol.PointedAtType, other.PointedAtType);
        }

        public override bool VisitProperty(IPropertySymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.RefKind == other.RefKind
                && Visit(symbol.Type, other.Type);
        }

        public override bool VisitRangeVariable(IRangeVariableSymbol symbol, ISymbol? argument)
        {
            // NOTE: This comparison is weak; there is no type assigned to the range
            // variable symbol, we can only compare by name which is unfortunate
            // See the following issue for why range variables cannot have types
            // https://github.com/dotnet/roslyn/issues/81379
            return true;
        }

        public override bool VisitTypeParameter(ITypeParameterSymbol symbol, ISymbol? argument)
        {
            var other = UpcastAssert(symbol, argument);
            return symbol.HasConstructorConstraint == other.HasConstructorConstraint
                && symbol.HasNotNullConstraint == other.HasNotNullConstraint
                && symbol.HasReferenceTypeConstraint == other.HasReferenceTypeConstraint
                && symbol.HasUnmanagedTypeConstraint == other.HasUnmanagedTypeConstraint
                && symbol.HasValueTypeConstraint == other.HasValueTypeConstraint
                && VisitMany(symbol.ConstraintTypes, other.ConstraintTypes)
                ;
        }

        public bool VisitMany(IReadOnlyList<ISymbol> symbols, IReadOnlyList<ISymbol> other)
        {
            if (symbols.Count != other.Count)
            {
                return false;
            }

            foreach (var (symbol, otherSymbol) in symbols.Zip(other))
            {
                if (!Visit(symbol, otherSymbol))
                {
                    return false;
                }
            }

            return true;
        }

        private static TSymbol UpcastAssert<TSymbol>(TSymbol symbol, ISymbol? argument)
            where TSymbol : ISymbol
        {
            return FixalisAssert.OfType<TSymbol>(argument);
        }
    }
}

