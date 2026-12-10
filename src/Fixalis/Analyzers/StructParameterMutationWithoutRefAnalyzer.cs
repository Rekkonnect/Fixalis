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
public sealed class StructParameterMutationWithoutRefAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.ConstructorDeclaration);
    }

    private void AnalyzeDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken)
            is not IMethodSymbol method)
        {
            return;
        }

        if (method.IsExtern || method.IsAbstract)
        {
            return;
        }

        var body = GetBody(context.Node);
        if (body is null)
        {
            return;
        }

        var parameters = method.Parameters
            .Where(static parameter =>
                parameter.RefKind == RefKind.None
                && IsUserDefinedMutableStruct(parameter.Type))
            .ToArray();

        if (parameters.Length == 0)
        {
            return;
        }

        var operation = context.SemanticModel.GetOperation(body, context.CancellationToken);
        if (operation is null)
        {
            return;
        }

        var walker = new MutationWalker(body, parameters);
        walker.Walk(operation);

        foreach (var state in walker.States)
        {
            var mutation = state.GetReportedMutation();
            if (mutation is null)
            {
                continue;
            }

            var location = mutation.GetLocation();
            if (location is not null)
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0040(location));
            }
        }
    }

    private static SyntaxNode? GetBody(SyntaxNode declaration)
    {
        return declaration switch
        {
            MethodDeclarationSyntax method => (SyntaxNode?)method.Body
                ?? method.ExpressionBody?.Expression,
            LocalFunctionStatementSyntax localFunction => (SyntaxNode?)localFunction.Body
                ?? localFunction.ExpressionBody?.Expression,
            ConstructorDeclarationSyntax constructor => (SyntaxNode?)constructor.Body
                ?? constructor.ExpressionBody?.Expression,
            _ => null,
        };
    }

    private static bool IsUserDefinedMutableStruct(ITypeSymbol type)
    {
        return type is INamedTypeSymbol
        {
            TypeKind: TypeKind.Struct,
            IsReadOnly: false,
        } namedType
            && namedType.DeclaringSyntaxReferences.Length > 0;
    }

    private sealed class ParameterState
    {
        public ParameterState(IParameterSymbol symbol)
        {
            Symbol = symbol;
        }

        public IParameterSymbol Symbol { get; }

        public List<Mutation> Mutations { get; } = new();

        public List<SyntaxNode> Reads { get; } = new();

        public void AddMutation(SyntaxNode location, SyntaxNode expression)
        {
            Mutations.Add(new Mutation(location, expression));
        }

        public void AddRead(SyntaxNode read)
        {
            Reads.Add(read);
        }

        public SyntaxNode? GetReportedMutation()
        {
            if (Mutations.Count == 0)
            {
                return null;
            }

            var lastMutation = Mutations
                .OrderByDescending(static mutation => mutation.Location.SpanStart)
                .First();

            var hasUsageAfterMutation = Reads.Any(read =>
                read.SpanStart > lastMutation.Location.SpanStart
                && !Mutations.Any(mutation => mutation.Expression.Span.Contains(read.Span)));

            return hasUsageAfterMutation ? null : lastMutation.Location;
        }
    }

    private readonly record struct Mutation(
        SyntaxNode Location,
        SyntaxNode Expression);

    private sealed class MutationWalker
    {
        private readonly SyntaxNode _body;
        private readonly HashSet<IParameterReferenceOperation> _writes = new();
        private readonly List<ParameterState> _states = new();

        public MutationWalker(SyntaxNode body, IReadOnlyList<IParameterSymbol> parameters)
        {
            _body = body;

            foreach (var parameter in parameters)
            {
                _states.Add(new ParameterState(parameter));
            }
        }

        public IReadOnlyList<ParameterState> States => _states;

        public void Walk(IOperation operation)
        {
            foreach (var descendant in operation.DescendantsAndSelf())
            {
                switch (descendant)
                {
                    case IInvocationOperation invocation:
                        AnalyzeInvocation(invocation);
                        break;

                    case ISimpleAssignmentOperation assignment:
                        AnalyzeAssignment(assignment.Target, assignment.Syntax);
                        break;

                    case ICompoundAssignmentOperation assignment:
                        AnalyzeAssignment(assignment.Target, assignment.Syntax);
                        break;

                    case ICoalesceAssignmentOperation assignment:
                        AnalyzeAssignment(assignment.Target, assignment.Syntax);
                        break;

                    case IIncrementOrDecrementOperation increment:
                        AnalyzeAssignment(increment.Target, increment.Syntax);
                        break;

                    case IArgumentOperation argument:
                        AnalyzeArgument(argument);
                        break;

                    case IParameterReferenceOperation reference:
                        AnalyzeReference(reference);
                        break;
                }
            }
        }

        private void AnalyzeInvocation(IInvocationOperation invocation)
        {
            var receiver = invocation.Instance;
            if (receiver is null
                && invocation.TargetMethod.IsExtensionMethod
                && invocation.Arguments.Length > 0)
            {
                receiver = invocation.Arguments[0].Value;
            }

            var parameter = FindRootParameter(receiver);
            var state = FindState(parameter);
            if (state is null || !IsMutatingInvocation(invocation, receiver))
            {
                return;
            }

            AddMutation(state, invocation.Syntax, invocation.Syntax, parameter!);
        }

        private void AnalyzeAssignment(IOperation target, SyntaxNode expression)
        {
            var parameter = FindRootParameter(target);
            var state = FindState(parameter);
            if (state is null)
            {
                return;
            }

            // A whole-parameter assignment changes the local copy but is not a
            // member mutation. Keep it out of the read set, but do not report it.
            if (target == parameter)
            {
                _writes.Add(parameter!);
                return;
            }

            AddMutation(state, target.Syntax, expression, parameter!);
        }

        private void AnalyzeArgument(IArgumentOperation argument)
        {
            var parameter = FindRootParameter(argument.Value);
            if (parameter is null)
            {
                return;
            }

            if (argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out)
            {
                _writes.Add(parameter);

                var state = FindState(parameter);
                state?.AddRead(argument.Syntax);
            }
        }

        private void AnalyzeReference(IParameterReferenceOperation reference)
        {
            if (_writes.Contains(reference))
            {
                return;
            }

            var state = FindState(reference);
            if (state is null)
            {
                return;
            }

            if (reference.Parent is INameOfOperation)
            {
                return;
            }

            state.AddRead(reference.Syntax);
        }

        private void AddMutation(
            ParameterState state,
            SyntaxNode location,
            SyntaxNode expression,
            IParameterReferenceOperation receiver)
        {
            _writes.Add(receiver);

            // A conditional or deferred mutation is not guaranteed to run, and
            // a mutation in a nested function applies to a captured copy. Both
            // are outside the rule's "mutation is guaranteed" condition.
            if (IsConditionalOrNested(expression))
            {
                return;
            }

            state.AddMutation(location, expression);
        }

        private bool IsConditionalOrNested(SyntaxNode node)
        {
            for (var current = node; current is not null && current != _body; current = current.Parent)
            {
                if (current is IfStatementSyntax
                    or SwitchStatementSyntax
                    or SwitchExpressionSyntax
                    or WhileStatementSyntax
                    or DoStatementSyntax
                    or ForStatementSyntax
                    or ForEachStatementSyntax
                    or ConditionalExpressionSyntax
                    or ConditionalAccessExpressionSyntax
                    or TryStatementSyntax
                    or CatchClauseSyntax
                    or FinallyClauseSyntax
                    or AnonymousFunctionExpressionSyntax
                    or LocalFunctionStatementSyntax)
                {
                    return true;
                }

                if (current is BinaryExpressionSyntax binary
                    && (binary.IsKind(SyntaxKind.LogicalAndExpression)
                        || binary.IsKind(SyntaxKind.LogicalOrExpression)))
                {
                    return true;
                }
            }

            return false;
        }

        private ParameterState? FindState(IParameterReferenceOperation? reference)
        {
            if (reference is null)
            {
                return null;
            }

            return _states.FirstOrDefault(state =>
                SymbolEqualityComparer.Default.Equals(state.Symbol, reference.Parameter));
        }

        private static IParameterReferenceOperation? FindRootParameter(IOperation? operation)
        {
            while (operation is not null)
            {
                switch (operation)
                {
                    case IConversionOperation conversion:
                        operation = conversion.Operand;
                        break;

                    case IParenthesizedOperation parenthesized:
                        operation = parenthesized.Operand;
                        break;

                    case IFieldReferenceOperation field:
                        operation = field.Instance;
                        break;

                    case IPropertyReferenceOperation property:
                        operation = property.Instance;
                        break;

                    case IParameterReferenceOperation parameter:
                        return parameter;

                    default:
                        return null;
                }
            }

            return null;
        }

        private static bool IsMutatingInvocation(
            IInvocationOperation invocation,
            IOperation? receiver)
        {
            var method = invocation.TargetMethod;
            if (receiver?.Type is null)
            {
                return false;
            }

            if (method.IsExtensionMethod)
            {
                return method.Parameters.Length > 0
                    && SymbolEqualityComparer.Default.Equals(
                        method.Parameters[0].Type,
                        receiver.Type)
                    && method.Parameters[0].RefKind is RefKind.Ref or RefKind.Out;
            }

            // Only methods declared on the receiver's own struct mutate that
            // struct. Object/interface methods either box or do not touch the
            // parameter, so they must not produce a diagnostic.
            if (method.ContainingType.TypeKind == TypeKind.Interface)
            {
                return false;
            }

            if (!SymbolEqualityComparer.Default.Equals(method.ContainingType, receiver.Type))
            {
                return false;
            }

            if (method.IsReadOnly || method.ContainingType.IsReadOnly)
            {
                return false;
            }

            if (method.IsOverride
                && method.Name is "ToString" or "GetHashCode" or "Equals")
            {
                return false;
            }

            return true;
        }
    }
}
