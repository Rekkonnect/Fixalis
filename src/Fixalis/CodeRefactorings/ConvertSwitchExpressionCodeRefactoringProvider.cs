// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Composition;

namespace Fixalis.CodeRefactorings;

/// <summary>
/// Converts a switch expression assigned to one local into a switch statement
/// that assigns the same local in every arm, and back. Both directions are
/// limited to trivial assignments: every arm assigns one local and does nothing
/// else. A <c>ref</c> local, a ref assignment or any other statement makes the
/// conversion change what the code aliases, so it is refused.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(ConvertSwitchExpressionCodeRefactoringProvider))]
public sealed class ConvertSwitchExpressionCodeRefactoringProvider
    : CodeRefactoringProvider
{
    public const string ExpressionToStatementTitle
        = "Convert the switch expression to a switch statement";

    public const string StatementToExpressionTitle
        = "Convert the switch statement to a switch expression";

    public const string EquivalenceKey = nameof(ConvertSwitchExpressionCodeRefactoringProvider);

    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        var text = await context.Document.GetTextAsync(context.CancellationToken);

        if (root is null || semanticModel is null)
        {
            return;
        }

        var node = root.FindNode(context.Span, getInnermostNodeForTie: true);
        var switchExpression = node.FirstAncestorOrSelf<SwitchExpressionSyntax>();

        if (switchExpression is not null
            && TryGetExpressionTarget(
                switchExpression, semanticModel, out var target))
        {
            var replacement = RenderStatement(switchExpression, target, text);

            context.RegisterRefactoring(
                CodeAction.Create(
                    ExpressionToStatementTitle,
                    cancellationToken => ReplaceAsync(
                        context.Document, target.ContainerSpan, replacement, cancellationToken),
                    EquivalenceKey));

            return;
        }

        var switchStatement = node.FirstAncestorOrSelf<SwitchStatementSyntax>();

        if (switchStatement is not null
            && TryGetStatementTarget(switchStatement, semanticModel, out var statementTarget))
        {
            var replacement = RenderExpression(switchStatement, statementTarget, text);

            context.RegisterRefactoring(
                CodeAction.Create(
                    StatementToExpressionTitle,
                    cancellationToken => ReplaceAsync(
                        context.Document,
                        statementTarget.Span,
                        replacement,
                        cancellationToken),
                    EquivalenceKey));
        }
    }

    private static bool TryGetExpressionTarget(
        SwitchExpressionSyntax switchExpression,
        SemanticModel semanticModel,
        out ExpressionTarget target)
    {
        target = default;

        if (switchExpression.Parent is EqualsValueClauseSyntax
            {
                Parent: VariableDeclaratorSyntax
                {
                    Parent: VariableDeclarationSyntax
                    {
                        Parent: LocalDeclarationStatementSyntax declaration,
                    },
                },
            })
        {
            if (declaration.Modifiers.Any(SyntaxKind.RefKeyword)
                || declaration.Modifiers.Any(SyntaxKind.ConstKeyword))
            {
                return false;
            }

            if (semanticModel.GetDeclaredSymbol(
                    declaration.Declaration.Variables[0],
                    CancellationToken.None) is not ILocalSymbol local
                || local.IsRef)
            {
                return false;
            }

            string typeText = local.Type.ToDisplayString(
                SymbolDisplayFormat.MinimallyQualifiedFormat);

            target = new(
                declaration.Span,
                local.Name,
                typeText,
                declaration.SpanStart);

            return true;
        }

        if (switchExpression.Parent is AssignmentExpressionSyntax
            {
                Left: IdentifierNameSyntax localName,
                Parent: ExpressionStatementSyntax statement,
            } assignment
            && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
            && semanticModel.GetSymbolInfo(localName).Symbol is ILocalSymbol assignedLocal
            && !assignedLocal.IsRef)
        {
            target = new(
                statement.Span,
                assignedLocal.Name,
                null,
                statement.SpanStart);

            return true;
        }

        return false;
    }

    private static string RenderStatement(
        SwitchExpressionSyntax switchExpression,
        ExpressionTarget target,
        SourceText text)
    {
        string newLine = GetNewLine(text);
        string indentation = GetIndentation(text, target.ContainerSpanStart) ?? string.Empty;
        var builder = new System.Text.StringBuilder();

        if (target.TypeText is not null)
        {
            builder.Append(target.TypeText)
                .Append(' ')
                .Append(target.LocalName)
                .Append(';')
                .Append(newLine);
        }

        // The document's existing leading whitespace stays in front of the
        // replacement. Only a continuation line, after a declaration was
        // emitted, needs the indentation repeated.
        if (target.TypeText is not null)
        {
            builder.Append(indentation);
        }

        builder.Append("switch (")
            .Append(switchExpression.GoverningExpression.ToString())
            .Append(')')
            .Append(newLine)
            .Append(indentation)
            .Append('{')
            .Append(newLine);

        foreach (var arm in switchExpression.Arms)
        {
            builder.Append(indentation)
                .Append("    ");

            if (IsDefaultPattern(arm.Pattern))
            {
                builder.Append("default:");
            }
            else
            {
                builder.Append("case ")
                    .Append(arm.Pattern.ToString());

                if (arm.WhenClause is not null)
                {
                    builder.Append(' ')
                        .Append(arm.WhenClause.ToString());
                }

                builder.Append(':');
            }

            builder.Append(newLine)
                .Append(indentation)
                .Append("        ");

            if (arm.Expression is ThrowExpressionSyntax throwExpression)
            {
                builder.Append("throw ")
                    .Append(throwExpression.Expression.ToString())
                    .Append(';')
                    .Append(newLine);
                continue;
            }

            builder.Append(target.LocalName)
                .Append(" = ")
                .Append(arm.Expression.ToString())
                .Append(';')
                .Append(newLine)
                .Append(indentation)
                .Append("        ")
                .Append("break;")
                .Append(newLine);
        }

        builder.Append(indentation)
            .Append('}');

        return builder.ToString();
    }

    private static bool TryGetStatementTarget(
        SwitchStatementSyntax switchStatement,
        SemanticModel semanticModel,
        out StatementTarget target)
    {
        target = default;

        if (switchStatement.Parent is not BlockSyntax
            || switchStatement.Sections.Count is 0)
        {
            return false;
        }

        ILocalSymbol? assignedLocal = null;

        foreach (var section in switchStatement.Sections)
        {
            var statements = section.Statements;

            if (statements.Count is 2
                && statements[1] is BreakStatementSyntax)
            {
                statements = SyntaxFactory.SingletonList(statements[0]);
            }

            if (statements.Count is not 1)
            {
                return false;
            }

            if (statements[0] is ThrowStatementSyntax)
            {
                continue;
            }

            if (statements[0] is not ExpressionStatementSyntax
                {
                    Expression: AssignmentExpressionSyntax
                    {
                        Left: IdentifierNameSyntax left,
                        Right: var right,
                    } assignment,
                }
                || !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                || right.DescendantNodesAndSelf().OfType<RefExpressionSyntax>().Any())
            {
                return false;
            }

            if (semanticModel.GetSymbolInfo(left).Symbol is not ILocalSymbol local
                || local.IsRef)
            {
                return false;
            }

            if (assignedLocal is not null
                && !SymbolEqualityComparer.Default.Equals(assignedLocal, local))
            {
                return false;
            }

            assignedLocal = local;
        }

        if (assignedLocal is null)
        {
            return false;
        }

        target = new(
            switchStatement.Span,
            assignedLocal.Name,
            switchStatement.SpanStart);

        return true;
    }

    private static string RenderExpression(
        SwitchStatementSyntax switchStatement,
        StatementTarget target,
        SourceText text)
    {
        string newLine = GetNewLine(text);
        string indentation = GetIndentation(text, target.SpanStart) ?? string.Empty;
        var builder = new System.Text.StringBuilder();

        builder.Append(target.LocalName)
            .Append(" = ")
            .Append(switchStatement.Expression.ToString())
            .Append(" switch")
            .Append(newLine)
            .Append(indentation)
            .Append('{')
            .Append(newLine);

        foreach (var section in switchStatement.Sections)
        {
            var statements = section.Statements;

            if (statements.Count is 2
                && statements[1] is BreakStatementSyntax)
            {
                statements = SyntaxFactory.SingletonList(statements[0]);
            }

            string value = statements[0] switch
            {
                ThrowStatementSyntax @throw
                    => $"throw {@throw.Expression}",
                ExpressionStatementSyntax
                {
                    Expression: AssignmentExpressionSyntax { Right: var right },
                } => right.ToString(),
                _ => string.Empty,
            };

            builder.Append(indentation)
                .Append("    ");

            if (section.Labels is [DefaultSwitchLabelSyntax])
            {
                builder.Append('_');
            }
            else if (section.Labels is [CaseSwitchLabelSyntax caseLabel])
            {
                builder.Append(caseLabel.Value.ToString());
            }
            else if (section.Labels is [CasePatternSwitchLabelSyntax patternLabel])
            {
                builder.Append(patternLabel.Pattern.ToString());

                if (patternLabel.WhenClause is not null)
                {
                    builder.Append(' ')
                        .Append(patternLabel.WhenClause.ToString());
                }
            }
            else
            {
                return string.Empty;
            }

            builder.Append(" => ")
                .Append(value)
                .Append(',')
                .Append(newLine);
        }

        builder.Append(indentation)
            .Append("};");

        return builder.ToString();
    }

    private static bool IsDefaultPattern(PatternSyntax pattern)
    {
        return pattern is DiscardPatternSyntax
            or VarPatternSyntax
            {
                Designation: DiscardDesignationSyntax,
            };
    }

    private static string? GetIndentation(SourceText text, int position)
    {
        var line = text.Lines.GetLineFromPosition(position);
        string before = text.ToString(TextSpan.FromBounds(line.Start, position));

        return before.Trim().Length is 0 ? before : string.Empty;
    }

    private static string GetNewLine(SourceText text)
    {
        return text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        TextSpan span,
        string replacement,
        CancellationToken cancellationToken)
    {
        if (replacement.Length is 0)
        {
            return document;
        }

        var text = await document.GetTextAsync(cancellationToken);
        return document.WithText(text.WithChanges(new TextChange(span, replacement)));
    }

    private readonly record struct ExpressionTarget(
        TextSpan ContainerSpan,
        string LocalName,
        string? TypeText,
        int ContainerSpanStart);

    private readonly record struct StatementTarget(
        TextSpan Span,
        string LocalName,
        int SpanStart);
}

