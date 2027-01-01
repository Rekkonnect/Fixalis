// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Collections.Immutable;
using Fixalis.Analyzers.DiagnosticHelpers;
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
public sealed class DynamicCodeCouldBeStaticAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterCompilationStartAction(static compilationContext =>
        {
            var state = new CompilationState();
            compilationContext.RegisterOperationAction(
                state.AnalyzeDynamicOperation,
                OperationKind.DynamicInvocation,
                OperationKind.DynamicMemberReference);
            compilationContext.RegisterOperationAction(
                state.AnalyzeInvocation,
                OperationKind.Invocation);
            // A dynamic argument turns a statically typed call into a dynamic
            // invocation, which the parameter-seeded analysis never sees.
            compilationContext.RegisterOperationAction(
                state.AnalyzeDynamicInvocation,
                OperationKind.DynamicInvocation);
            compilationContext.RegisterCompilationEndAction(state.Report);
        });
    }

    private sealed class CompilationState
    {
        private readonly ConcurrentDictionary<ISymbol, MethodState> _methods
            = new(SymbolEqualityComparer.Default);

        public void AnalyzeDynamicOperation(OperationAnalysisContext context)
        {
            if (context.Operation is IDynamicMemberReferenceOperation
                {
                    Parent: IDynamicInvocationOperation,
                })
            {
                return;
            }

            if (context.Operation is IDynamicInvocationOperation
                {
                    Operation: IDynamicMemberReferenceOperation staticMember,
                }
                && (staticMember.Instance?.Type as INamedTypeSymbol
                    ?? staticMember.ContainingType) is { } containingType)
            {
                foreach (var candidate in containingType.GetMembers(staticMember.MemberName)
                    .OfType<IMethodSymbol>()
                    .Where(static method => method.Parameters.Any(static parameter =>
                        parameter.Type.TypeKind == TypeKind.Dynamic)))
                {
                    _methods.GetOrAdd(candidate, static _ => new MethodState())
                        .HasDynamicCall = true;
                }
            }

            IDynamicMemberReferenceOperation member = context.Operation is IDynamicInvocationOperation dynamicInvocation
                ? (IDynamicMemberReferenceOperation)dynamicInvocation.Operation
                : (IDynamicMemberReferenceOperation)context.Operation;

            var method = GetAnalysisMethod(context.ContainingSymbol);
            if (method is null)
            {
                return;
            }

            var parameter = ResolveParameter(
                member.Instance,
                context.Operation.SemanticModel,
                context.CancellationToken);

            if (parameter is null)
            {
                return;
            }

            DynamicRequirement requirement = context.Operation is IDynamicInvocationOperation invocationOperation
                ? DynamicRequirement.ForMethod(member.MemberName, invocationOperation)
                : DynamicRequirement.ForProperty(member.MemberName);

            var methodState = _methods.GetOrAdd(method, static _ => new MethodState());
            var parameterState = methodState.GetParameter(parameter);
            parameterState.Requirements.Add(requirement);
            parameterState.Locations.Add(context.Operation.Syntax.GetLocation());
        }

        public void AnalyzeDynamicInvocation(OperationAnalysisContext context)
        {
            var invocation = (IDynamicInvocationOperation)context.Operation;
            var semanticModel = context.Operation.SemanticModel;
            if (semanticModel is null)
            {
                return;
            }

            var arguments = invocation.Arguments;
            for (int i = 0; i < arguments.Length; i++)
            {
                var argument = arguments[i] is IArgumentOperation argumentOperation
                    ? argumentOperation.Value
                    : arguments[i];

                if (IsExplicitDynamicCast(argument))
                {
                    // An explicit dynamic cast is a deliberate choice of the
                    // dynamic dispatch; there is nothing to recover.
                    continue;
                }

                if (semanticModel.GetTypeInfo(argument.Syntax, context.CancellationToken).Type
                    is not { TypeKind: TypeKind.Dynamic })
                {
                    continue;
                }

                var parameter = DynamicInvocationArgumentHelpers.ResolveParameter(
                    invocation,
                    i,
                    semanticModel,
                    context.CancellationToken);
                if (parameter is null)
                {
                    continue;
                }

                context.ReportDiagnostic(
                    DiagnosticsFactory.CreateFXL0028(argument.Syntax.GetLocation()));
            }
        }

        public void AnalyzeInvocation(OperationAnalysisContext context)
        {
            var invocation = (IInvocationOperation)context.Operation;
            var target = invocation.TargetMethod;

            if (!target.Parameters.Any(static parameter =>
                parameter.Type.TypeKind == TypeKind.Dynamic))
            {
                return;
            }

            var argumentTypes = new ITypeSymbol?[target.Parameters.Length];
            foreach (var argument in invocation.Arguments)
            {
                for (int i = 0; i < target.Parameters.Length; i++)
                {
                    if (SymbolEqualityComparer.Default.Equals(
                        argument.Parameter,
                        target.Parameters[i]))
                    {
                        argumentTypes[i] = GetStaticType(argument.Value);
                        break;
                    }
                }
            }

            var methodState = _methods.GetOrAdd(target, static _ => new MethodState());
            methodState.Calls.Add(new CallSite(argumentTypes));
        }

        public void Report(CompilationAnalysisContext context)
        {
            foreach (var pair in _methods)
            {
                var method = (IMethodSymbol)pair.Key;
                var methodState = pair.Value;
                if (methodState.HasDynamicCall)
                {
                    continue;
                }

                var calls = methodState.Calls.ToArray();
                if (calls.Length == 0)
                {
                    continue;
                }

                foreach (var parameterPair in methodState.Parameters)
                {
                    var parameter = (IParameterSymbol)parameterPair.Key;

                    int parameterIndex = GetParameterIndex(method, parameter);
                    if (parameterIndex < 0)
                    {
                        continue;
                    }

                    var requirements = parameterPair.Value.Requirements
                        .GroupBy(static requirement => requirement.Key)
                        .Select(static group => group.First())
                        .ToArray();

                    bool allCallersMatch = calls.All(call =>
                        call.TryGetType(parameterIndex, out var type)
                        && IsSourceType(type)
                        && requirements.All(requirement =>
                            HasMatchingMember((INamedTypeSymbol)type!, requirement, context.Compilation)));

                    if (!allCallersMatch)
                    {
                        continue;
                    }

                    foreach (var location in parameterPair.Value.Locations)
                    {
                        context.ReportDiagnostic(
                            DiagnosticsFactory.CreateFXL0028(location));
                    }
                }
            }
        }

        private static int GetParameterIndex(IMethodSymbol method, IParameterSymbol parameter)
        {
            for (int i = 0; i < method.Parameters.Length; i++)
            {
                if (SymbolEqualityComparer.Default.Equals(method.Parameters[i], parameter))
                {
                    return i;
                }
            }

            return -1;
        }

        private static IMethodSymbol? GetAnalysisMethod(ISymbol? symbol)
        {
            while (symbol is IMethodSymbol method
                && method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction)
            {
                symbol = method.ContainingSymbol;
            }

            return symbol as IMethodSymbol;
        }

        private static IParameterSymbol? ResolveParameter(
            IOperation? operation,
            SemanticModel? semanticModel,
            CancellationToken cancellationToken)
        {
            while (operation is IConversionOperation conversion)
            {
                operation = conversion.Operand;
            }

            if (operation is IParameterReferenceOperation parameterReference)
            {
                return parameterReference.Parameter;
            }

            if (operation is ILocalReferenceOperation localReference
                && semanticModel is not null)
            {
                foreach (var syntaxReference in localReference.Local.DeclaringSyntaxReferences)
                {
                    if (syntaxReference.GetSyntax(cancellationToken)
                        is not VariableDeclaratorSyntax
                        {
                            Initializer.Value: { } initializer,
                        })
                    {
                        continue;
                    }

                    return ResolveParameter(
                        semanticModel.GetOperation(initializer, cancellationToken),
                        semanticModel,
                        cancellationToken);
                }
            }

            return null;
        }

        internal static ITypeSymbol? GetStaticType(IOperation operation)
        {
            while (operation is IConversionOperation conversion)
            {
                operation = conversion.Operand;
            }

            return operation.Type;
        }

        private static bool IsExplicitDynamicCast(IOperation argument)
        {
            return argument is IConversionOperation { IsImplicit: false } conversion
                && conversion.Type?.TypeKind is TypeKind.Dynamic;
        }

        private static bool IsSourceType(ITypeSymbol? type)
        {
            return type is INamedTypeSymbol
            {
                TypeKind: TypeKind.Class or TypeKind.Struct,
                DeclaringSyntaxReferences.Length: > 0,
            };
        }

        private static bool HasMatchingMember(
            INamedTypeSymbol namedType,
            DynamicRequirement requirement,
            Compilation compilation)
        {
            if (requirement.Kind is DynamicRequirementKind.Property)
            {
                return namedType.GetMembers(requirement.Name)
                    .OfType<IPropertySymbol>()
                    .Any(static property =>
                        !property.IsStatic
                        && property.DeclaredAccessibility == Accessibility.Public
                        && property.GetMethod is not null);
            }

            return namedType.GetMembers(requirement.Name)
                .OfType<IMethodSymbol>()
                .Any(method =>
                    !method.IsStatic
                    && !method.IsGenericMethod
                    && method.DeclaredAccessibility == Accessibility.Public
                    && method.Parameters.Length == requirement.ParameterTypes.Length
                    && method.Parameters
                        .Zip(
                            requirement.ParameterTypes,
                            (parameter, argumentType) =>
                                compilation.ClassifyConversion(
                                    argumentType,
                                    parameter.Type).IsImplicit)
                        .All(static valid => valid));
        }
    }

    private sealed class MethodState
    {
        private readonly ConcurrentDictionary<ISymbol, ParameterState> _parameters
            = new(SymbolEqualityComparer.Default);

        public ConcurrentBag<CallSite> Calls { get; } = [];

        public bool HasDynamicCall { get; set; }

        public ConcurrentDictionary<ISymbol, ParameterState> Parameters => _parameters;

        public ParameterState GetParameter(IParameterSymbol parameter)
        {
            return _parameters.GetOrAdd(parameter, static _ => new ParameterState());
        }
    }

    private sealed class ParameterState
    {
        public ConcurrentBag<DynamicRequirement> Requirements { get; } = [];

        public ConcurrentBag<Location> Locations { get; } = [];
    }

    private sealed record CallSite(ITypeSymbol?[] ArgumentTypes)
    {
        public bool TryGetType(int index, out ITypeSymbol? type)
        {
            if (index < 0 || index >= ArgumentTypes.Length)
            {
                type = null;
                return false;
            }

            type = ArgumentTypes[index];
            return type is not null && type.TypeKind != TypeKind.Dynamic;
        }
    }

    private enum DynamicRequirementKind
    {
        Method,
        Property,
    }

    private sealed record DynamicRequirement(
        DynamicRequirementKind Kind,
        string Name,
        ImmutableArray<ITypeSymbol> ParameterTypes)
    {
        public string Key { get; } = Kind + ":" + Name + ":" + ParameterTypes.Length;

        public static DynamicRequirement ForMethod(
            string name,
            IDynamicInvocationOperation invocation)
        {
            return new(
                DynamicRequirementKind.Method,
                name,
                invocation.Arguments
                    .Select(static argument => CompilationState.GetStaticType(argument))
                    .OfType<ITypeSymbol>()
                    .ToImmutableArray());
        }

        public static DynamicRequirement ForProperty(string name)
        {
            return new(
                DynamicRequirementKind.Property,
                name,
                ImmutableArray<ITypeSymbol>.Empty);
        }
    }
}

