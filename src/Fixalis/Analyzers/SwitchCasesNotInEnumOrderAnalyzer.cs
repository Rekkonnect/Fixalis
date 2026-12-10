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
public sealed class SwitchCasesNotInEnumOrderAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeSwitchStatement,
            SyntaxKind.SwitchStatement);
        context.RegisterSyntaxNodeAction(
            AnalyzeSwitchExpression,
            SyntaxKind.SwitchExpression);
    }

    private void AnalyzeSwitchStatement(SyntaxNodeAnalysisContext context)
    {
        var switchStatement = (SwitchStatementSyntax)context.Node;

        if (!TryGetEnumType(switchStatement.Expression, context.SemanticModel, context.CancellationToken, out var enumType))
        {
            return;
        }

        var sections = switchStatement.Sections;
        var enumOrder = GetEnumDeclarationOrder(enumType);

        int? lastIndex = null;

        foreach (var section in sections)
        {
            foreach (var label in section.Labels)
            {
                if (label is not CaseSwitchLabelSyntax caseLabel)
                {
                    continue;
                }

                var memberName = GetMemberName(caseLabel.Value, context.SemanticModel, context.CancellationToken);
                if (memberName is null)
                {
                    continue;
                }

                if (enumOrder.TryGetValue(memberName, out var currentIndex))
                {
                    if (lastIndex.HasValue && currentIndex < lastIndex.Value)
                    {
                        var location = caseLabel.GetLocation();
                        if (location is not null)
                        {
                            ReportDiagnostic(context,
                                DiagnosticsFactory.CreateFXL0033(location));
                        }
                        return;
                    }

                    lastIndex = currentIndex;
                }
            }
        }
    }

    private void AnalyzeSwitchExpression(SyntaxNodeAnalysisContext context)
    {
        var switchExpression = (SwitchExpressionSyntax)context.Node;

        if (!TryGetEnumType(switchExpression.GoverningExpression, context.SemanticModel, context.CancellationToken, out var enumType))
        {
            return;
        }

        var arms = switchExpression.Arms;
        var enumOrder = GetEnumDeclarationOrder(enumType);

        int? lastIndex = null;

        foreach (var arm in arms)
        {
            var memberName = GetMemberName(arm.Pattern, context.SemanticModel, context.CancellationToken);
            if (memberName is null)
            {
                continue;
            }

            if (enumOrder.TryGetValue(memberName, out var currentIndex))
            {
                if (lastIndex.HasValue && currentIndex < lastIndex.Value)
                {
                    var location = arm.GetLocation();
                    if (location is not null)
                    {
                        ReportDiagnostic(context,
                            DiagnosticsFactory.CreateFXL0033(location));
                    }
                    return;
                }

                lastIndex = currentIndex;
            }
        }
    }

    private static bool TryGetEnumType(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out INamedTypeSymbol enumType)
    {
        enumType = null!;

        var typeInfo = semanticModel.GetTypeInfo(expression, cancellationToken);
        var type = typeInfo.Type ?? typeInfo.ConvertedType;

        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } namedEnumType)
        {
            return false;
        }

        // The declaration order of a [Flags] enum does not convey a meaningful
        // ordering, so requiring cases to follow it would be misleading.
        bool isFlags = namedEnumType.GetAttributes().Any(
            static attribute => attribute.AttributeClass?.ToDisplayString()
                == "System.FlagsAttribute");
        if (isFlags)
        {
            return false;
        }

        enumType = namedEnumType;
        return true;
    }

    private static Dictionary<string, int> GetEnumDeclarationOrder(INamedTypeSymbol enumType)
    {
        var order = new Dictionary<string, int>();
        var members = enumType.GetMembers().OfType<IFieldSymbol>();

        int index = 0;
        foreach (var member in members)
        {
            order[member.Name] = index++;
        }

        return order;
    }

    private static string? GetMemberName(
        SyntaxNode node,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (node is ConstantPatternSyntax constantPattern)
        {
            node = constantPattern.Expression;
        }

        if (node is MemberAccessExpressionSyntax memberAccess)
        {
            return memberAccess.Name.Identifier.Text;
        }

        if (node is IdentifierNameSyntax identifier)
        {
            return identifier.Identifier.Text;
        }

        return null;
    }
}

