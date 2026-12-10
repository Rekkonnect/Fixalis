// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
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
public sealed class UnnecessaryRefOnReferenceTypeAnalyzer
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
            var delegateMethods = new ConcurrentDictionary<IMethodSymbol, byte>(
                SymbolEqualityComparer.Default);
            var candidates = new ConcurrentBag<(Diagnostic Diagnostic, IMethodSymbol Method)>();

            // A delegate fixes the ref signature. If the method is used as a
            // delegate, removing ref would break the conversion even when the
            // body never writes the parameter.
            compilationContext.RegisterOperationAction(
                operationContext =>
                {
                    if (operationContext.Operation is IMethodReferenceOperation reference
                        && reference.Method.Parameters.Any(static parameter =>
                            parameter.RefKind == RefKind.Ref))
                    {
                        delegateMethods.TryAdd(reference.Method, 0);
                    }
                },
                OperationKind.MethodReference);

            compilationContext.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeDeclaration(syntaxContext, candidates),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.LocalFunctionStatement,
                SyntaxKind.ConstructorDeclaration);

            compilationContext.RegisterCompilationEndAction(compilationContext =>
            {
                foreach (var candidate in candidates)
                {
                    if (!delegateMethods.ContainsKey(candidate.Method))
                    {
                        compilationContext.ReportDiagnostic(candidate.Diagnostic);
                    }
                }
            });
        });
    }

    private static void AnalyzeDeclaration(
        SyntaxNodeAnalysisContext context,
        ConcurrentBag<(Diagnostic Diagnostic, IMethodSymbol Method)> candidates)
    {
        var declaration = context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(declaration, context.CancellationToken)
            is not IMethodSymbol method)
        {
            return;
        }

        if (method.IsExtern || method.IsAbstract)
        {
            return;
        }

        // Overrides, virtual members and interface members share their signature
        // with other declarations. A derived implementation may reassign the
        // parameter even when this body does not, so reporting here would be a
        // false positive for those implementations.
        if (HasFixedSignature(method))
        {
            return;
        }

        var body = GetBody(declaration);
        if (body is null)
        {
            return;
        }

        var parameterSyntaxes = GetParameterSyntaxes(declaration);

        var operation = context.SemanticModel.GetOperation(body, context.CancellationToken);
        if (operation is null)
        {
            // When the body cannot be analyzed, keeping the diagnostic could
            // suggest removing a ref that is actually required. Stay silent.
            return;
        }

        for (var index = 0;
            index < method.Parameters.Length && index < parameterSyntaxes.Count;
            index++)
        {
            var parameter = method.Parameters[index];
            if (parameter.RefKind != RefKind.Ref)
            {
                continue;
            }

            if (!CanBeReferenceValue(parameter.Type))
            {
                continue;
            }

            if (IsWritten(parameter, operation))
            {
                continue;
            }

            var location = parameterSyntaxes[index].Identifier.GetLocation();
            if (location is not null)
            {
                candidates.Add((
                    DiagnosticsFactory.CreateFXL0039(location),
                    method));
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

    private static IReadOnlyList<ParameterSyntax> GetParameterSyntaxes(
        SyntaxNode declaration)
    {
        return declaration switch
        {
            MethodDeclarationSyntax method => method.ParameterList.Parameters,
            LocalFunctionStatementSyntax localFunction => localFunction.ParameterList.Parameters,
            ConstructorDeclarationSyntax constructor => constructor.ParameterList.Parameters,
            _ => [],
        };
    }

    private static bool CanBeReferenceValue(ITypeSymbol type)
    {
        // Pointers and function pointers are value types in Roslyn's type
        // system, but the issue explicitly includes them: reassigning the
        // pointer variable still requires ref.
        if (type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer)
        {
            return true;
        }

        if (type.IsValueType)
        {
            return false;
        }

        // An unconstrained type parameter may be a value type at runtime, where
        // ref genuinely matters. Only report type parameters constrained to be
        // reference types.
        if (type.TypeKind == TypeKind.TypeParameter)
        {
            return type.IsReferenceType == true;
        }

        return true;
    }

    private static bool IsWritten(
        IParameterSymbol parameter,
        IOperation operation)
    {
        foreach (var descendant in operation.DescendantsAndSelf())
        {
            if (descendant is not IParameterReferenceOperation reference)
            {
                continue;
            }

            if (!SymbolEqualityComparer.Default.Equals(reference.Parameter, parameter))
            {
                continue;
            }

            if (IsWriteOrAlias(reference))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWriteOrAlias(IParameterReferenceOperation reference)
    {
        // `ref local = ref parameter` and `return ref parameter` expose the
        // caller's variable through an alias. The alias may be assigned later,
        // which is not visible as a write to the parameter itself.
        if (reference.Syntax.Ancestors().Any(static node => node is RefExpressionSyntax))
        {
            return true;
        }

        var current = (IOperation)reference;
        while (current.Parent is IConversionOperation conversion
            && conversion.Operand == current)
        {
            current = conversion;
        }

        for (var parent = current.Parent; parent is not null; parent = parent.Parent)
        {
            switch (parent)
            {
                case ISimpleAssignmentOperation assignment
                    when IsDirectTarget(assignment.Target, current):
                    return true;

                case ICompoundAssignmentOperation assignment
                    when IsDirectTarget(assignment.Target, current):
                    return true;

                case ICoalesceAssignmentOperation assignment
                    when IsDirectTarget(assignment.Target, current):
                    return true;

                case IIncrementOrDecrementOperation increment
                    when IsDirectTarget(increment.Target, current):
                    return true;

                case IDeconstructionAssignmentOperation deconstruction
                    when Contains(deconstruction.Target, reference):
                    return true;

                case IArgumentOperation argument
                    when argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out:
                    return true;
            }

            // Member mutations (`parameter.Property = value`,
            // `parameter[index] = value`) do not reassign the parameter itself,
            // so they are not writes for the purpose of this rule.
            if (parent is ITupleOperation
                or IConversionOperation
                or IParenthesizedOperation)
            {
                continue;
            }

            break;
        }

        return false;
    }

    private static bool IsDirectTarget(IOperation target, IOperation current)
    {
        while (target is IParenthesizedOperation parenthesized)
        {
            target = parenthesized.Operand;
        }

        return target == current;
    }

    private static bool Contains(IOperation root, IOperation target)
    {
        if (root == target)
        {
            return true;
        }

        foreach (var descendant in root.Descendants())
        {
            if (descendant == target)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasFixedSignature(IMethodSymbol method)
    {
        if (method.IsOverride || method.IsVirtual || method.IsAbstract)
        {
            return true;
        }

        if (method.ExplicitInterfaceImplementations.Length > 0)
        {
            return true;
        }

        var containingType = method.ContainingType;
        if (containingType is null
            || containingType.TypeKind is TypeKind.Interface or TypeKind.Delegate)
        {
            return true;
        }

        foreach (var interfaceType in containingType.AllInterfaces)
        {
            foreach (var interfaceMethod in interfaceType.GetMembers(method.Name).OfType<IMethodSymbol>())
            {
                var implementation = containingType.FindImplementationForInterfaceMember(interfaceMethod);
                if (SymbolEqualityComparer.Default.Equals(implementation, method))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
