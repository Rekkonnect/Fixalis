// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class RangeForEachAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string RangeTypeName = "System.Range";
    private const string GetEnumeratorMethodName = "GetEnumerator";
    private const string CurrentMemberName = "Current";
    private const string MoveNextMethodName = "MoveNext";
    private const string GenericEnumerableTypeName = "System.Collections.Generic.IEnumerable<T>";
    private const string NonGenericEnumerableTypeName = "System.Collections.IEnumerable";
    private const int MaxEnumerationShapeDepth = 4;

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterCompilationStartAction(AnalyzeCompilation);
    }

    private static void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        var rangeEnumerators = FindRangeEnumerators(context.Compilation);
        if (rangeEnumerators.Count is not 1)
        {
            // No range enumerator is available, or several competing ones make
            // the foreach expansion ambiguous; neither case is reportable.
            return;
        }

        context.RegisterSyntaxNodeAction(
            nodeContext => AnalyzeForStatement(nodeContext),
            SyntaxKind.ForStatement);
    }

    private static IReadOnlyList<IMethodSymbol> FindRangeEnumerators(Compilation compilation)
    {
        var matches = new List<IMethodSymbol>();

        AddMatches(matches, compilation.Assembly.GlobalNamespace);

        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly)
            {
                continue;
            }

            // Cheap pre-filter: metadata assemblies that cannot declare
            // extension methods are skipped without walking their namespaces.
            if (!assembly.MightContainExtensionMethods)
            {
                continue;
            }

            AddMatches(matches, assembly.GlobalNamespace);
        }

        return matches
            .Distinct<IMethodSymbol>(SymbolEqualityComparer.Default)
            .ToList();
    }

    private static void AddMatches(List<IMethodSymbol> matches, INamespaceSymbol @namespace)
    {
        var visited = new HashSet<INamespaceSymbol>(SymbolEqualityComparer.Default);
        var pending = new Stack<INamespaceSymbol>();
        pending.Push(@namespace);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current))
            {
                continue;
            }

            foreach (var member in current.GetMembers())
            {
                if (member is INamespaceSymbol nestedNamespace)
                {
                    pending.Push(nestedNamespace);
                    continue;
                }

                if (member is INamedTypeSymbol type)
                {
                    foreach (var method in type.GetMembers(GetEnumeratorMethodName)
                                 .OfType<IMethodSymbol>())
                    {
                        if (IsRangeEnumerator(method))
                        {
                            matches.Add(method);
                        }
                    }
                }
            }
        }
    }

    private static bool IsRangeEnumerator(IMethodSymbol method)
    {
        if (!method.IsExtensionMethod || method.Parameters.Length is not 1)
        {
            return false;
        }

        if (method.Parameters[0].Type.ToDisplayString() != RangeTypeName)
        {
            return false;
        }

        return CanBeEnumeratedByForEach(method.ReturnType);
    }

    private static bool CanBeEnumeratedByForEach(ITypeSymbol type)
    {
        return CanBeEnumeratedByForEach(type, depth: 0);
    }

    private static bool CanBeEnumeratedByForEach(ITypeSymbol type, int depth)
    {
        if (depth > MaxEnumerationShapeDepth)
        {
            return false;
        }

        if (IsEnumerable(type) || HasEnumeratorPattern(type))
        {
            return true;
        }

        return type.GetMembers(GetEnumeratorMethodName)
            .OfType<IMethodSymbol>()
            .Any(method =>
                !method.IsStatic
                && method.DeclaredAccessibility is Accessibility.Public
                && method.Parameters.Length is 0
                && CanBeEnumeratedByForEach(method.ReturnType, depth + 1));
    }

    private static bool IsEnumerable(ITypeSymbol type)
    {
        var definition = type.OriginalDefinition;
        if (definition.ToDisplayString() is GenericEnumerableTypeName
            or NonGenericEnumerableTypeName)
        {
            return true;
        }

        return type.AllInterfaces.Any(static @interface =>
            @interface.OriginalDefinition.ToDisplayString()
                is GenericEnumerableTypeName
                or NonGenericEnumerableTypeName);
    }

    private static bool HasEnumeratorPattern(ITypeSymbol type)
    {
        var hasMoveNext = type.GetMembers(MoveNextMethodName)
            .OfType<IMethodSymbol>()
            .Any(static method =>
                !method.IsStatic
                && method.DeclaredAccessibility is Accessibility.Public
                && method.Parameters.Length is 0
                && !method.ReturnsVoid);

        var hasCurrent = type.GetMembers(CurrentMemberName)
            .OfType<IPropertySymbol>()
            .Any(static property =>
                !property.IsStatic
                && property.DeclaredAccessibility is Accessibility.Public
                && property.GetMethod is not null);

        return hasMoveNext && hasCurrent;
    }

    private static void AnalyzeForStatement(SyntaxNodeAnalysisContext context)
    {
        var forStatement = (ForStatementSyntax)context.Node;

        var loopVariable = GetSingleLoopVariable(forStatement);
        if (loopVariable is null)
        {
            return;
        }

        if (!IsIntVariable(loopVariable, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        if (!IsRangeBoundCondition(forStatement.Condition, loopVariable.Identifier))
        {
            return;
        }

        if (!IsSingleIncrementor(forStatement.Incrementors, loopVariable.Identifier))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0082(forStatement.ForKeyword.GetLocation()));
    }

    private static VariableDeclaratorSyntax? GetSingleLoopVariable(ForStatementSyntax forStatement)
    {
        if (forStatement.Declaration is null
            || forStatement.Declaration.Variables.Count is not 1
            || forStatement.Initializers.Count is not 0)
        {
            return null;
        }

        return forStatement.Declaration.Variables[0];
    }

    private static bool IsIntVariable(
        VariableDeclaratorSyntax declarator,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        return semanticModel.GetDeclaredSymbol(
                declarator, cancellationToken) is ILocalSymbol local
            && local.Type.SpecialType is SpecialType.System_Int32;
    }

    private static bool IsRangeBoundCondition(
        ExpressionSyntax? condition,
        SyntaxToken identifier)
    {
        if (condition is not BinaryExpressionSyntax binary)
        {
            return false;
        }

        if (!binary.OperatorToken.IsKind(SyntaxKind.LessThanToken))
        {
            return false;
        }

        return IsIdentifierReference(binary.Left, identifier);
    }

    private static bool IsSingleIncrementor(
        SeparatedSyntaxList<ExpressionSyntax> incrementors,
        SyntaxToken identifier)
    {
        return incrementors.Count is 1
            && incrementors[0] is PostfixUnaryExpressionSyntax increment
            && increment.OperatorToken.IsKind(SyntaxKind.PlusPlusToken)
            && IsIdentifierReference(increment.Operand, identifier);
    }

    private static bool IsIdentifierReference(
        ExpressionSyntax expression,
        SyntaxToken identifier)
    {
        return expression is IdentifierNameSyntax identifierName
            && identifierName.Identifier.ValueText == identifier.ValueText;
    }
}

