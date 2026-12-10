// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports property-pattern subpatterns that do not follow the declaration
/// order of the matched members.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class PropertyPatternMemberOrderAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzePropertyPattern,
            SyntaxKind.PropertyPatternClause);
    }

    private void AnalyzePropertyPattern(SyntaxNodeAnalysisContext context)
    {
        var clause = (PropertyPatternClauseSyntax)context.Node;

        var matchedType = GetMatchedType(
            clause,
            context.SemanticModel,
            context.CancellationToken);
        if (matchedType is not INamedTypeSymbol namedType)
        {
            return;
        }

        var order = GetMemberOrder(namedType);
        int last = -1;

        foreach (var subpattern in clause.Subpatterns)
        {
            if (subpattern.NameColon?.Name is not IdentifierNameSyntax name)
            {
                continue;
            }

            ISymbol? member = context.SemanticModel
                .GetSymbolInfo(name, context.CancellationToken)
                .Symbol
                ?? namedType.GetMembers(name.Identifier.ValueText)
                    .FirstOrDefault(static candidate =>
                        candidate is IPropertySymbol or IFieldSymbol);

            if (member is null || !order.TryGetValue(member.OriginalDefinition, out int current))
            {
                continue;
            }

            if (current < last)
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0085(subpattern.GetLocation()));
                return;
            }

            last = current;
        }
    }

    private static ITypeSymbol? GetMatchedType(
        PropertyPatternClauseSyntax clause,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var ancestor in clause.Ancestors())
        {
            switch (ancestor)
            {
                case IsPatternExpressionSyntax isPattern:
                    return GetExpressionType(
                        isPattern.Expression,
                        semanticModel,
                        cancellationToken);

                case SwitchExpressionArmSyntax arm:
                    var switchExpression = arm.Parent?
                        .FirstAncestorOrSelf<SwitchExpressionSyntax>();
                    return switchExpression is null
                        ? null
                        : GetExpressionType(
                            switchExpression.GoverningExpression,
                            semanticModel,
                            cancellationToken);

                case CasePatternSwitchLabelSyntax label:
                    var switchStatement = label.Parent?
                        .FirstAncestorOrSelf<SwitchStatementSyntax>();
                    return switchStatement is null
                        ? null
                        : GetExpressionType(
                            switchStatement.Expression,
                            semanticModel,
                            cancellationToken);

                case RecursivePatternSyntax:
                    // A nested property pattern's type depends on the property
                    // it matches. The top-level pattern is analyzed separately,
                    // and nested clauses are skipped to stay conservative.
                    if (ancestor != clause.Parent)
                    {
                        return null;
                    }

                    break;
            }
        }

        return null;
    }

    private static ITypeSymbol? GetExpressionType(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var typeInfo = semanticModel.GetTypeInfo(expression, cancellationToken);
        return typeInfo.Type ?? typeInfo.ConvertedType;
    }

    private static Dictionary<ISymbol, int> GetMemberOrder(INamedTypeSymbol type)
    {
        var order = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
        int index = 0;

        foreach (var member in type.GetMembers())
        {
            if (member is IPropertySymbol or IFieldSymbol)
            {
                order[member.OriginalDefinition] = index++;
            }
        }

        return order;
    }
}

