// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using System.Text;

namespace Fixalis.CodeFixes;

/// <summary>
/// Replaces a long lambda or anonymous method body with the name of a local
/// function declared right after the statement that contains it. The delegate
/// signature supplies the parameter and return types, so the local function is
/// spelled out and the delegate keeps its type; a `var` target is spelled out
/// too, because a method group cannot be inferred.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ConvertLongBodyToLocalFunctionCodeFix))]
public sealed class ConvertLongBodyToLocalFunctionCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(ConvertLongBodyToLocalFunctionCodeFix);

    public const string TitleFormat = "Convert to the local function '{0}'";

    // A delegate target keeps its own name, so the local function is named after
    // the statement that assigns it. Statements without a name (an argument, a
    // return value) fall back to this.
    private const string FallbackName = "Local";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0098", "FXL0099"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var function = root?
            .FindNode(context.Span)
            .FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>();
        if (function?.Block is null)
        {
            return;
        }

        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        if (semanticModel is null)
        {
            return;
        }

        var conversion = TryPlan(function, semanticModel, context.CancellationToken);
        if (conversion is null)
        {
            return;
        }

        string title = string.Format(
            CultureInfo.InvariantCulture,
            TitleFormat,
            conversion.Name);

        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken => ApplyAsync(context.Document, conversion, cancellationToken),
                EquivalenceKey),
            context.Diagnostics);
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        Conversion conversion,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken);
        return document.WithText(text.WithChanges(conversion.Changes));
    }

    private static Conversion? TryPlan(
        AnonymousFunctionExpressionSyntax function,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (function.Block is not { } body)
        {
            return null;
        }

        // An expression tree target is a class, not a delegate, so it lands
        // here too: a local function cannot stand in for one.
        if (semanticModel.GetTypeInfo(function, cancellationToken).ConvertedType
            is not INamedTypeSymbol
            {
                TypeKind: TypeKind.Delegate,
                DelegateInvokeMethod: { } invoke,
            } delegateType)
        {
            return null;
        }

        if (delegateType.TypeArguments.Any(static argument => argument.IsAnonymousType))
        {
            return null;
        }

        var statement = function.FirstAncestorOrSelf<StatementSyntax>();
        if (statement?.Parent is not BlockSyntax)
        {
            return null;
        }

        // A local function cannot be declared inside a lambda or anonymous
        // method body.
        if (statement.Ancestors().OfType<AnonymousFunctionExpressionSyntax>().Any())
        {
            return null;
        }

        SourceText text = statement.SyntaxTree.GetText(cancellationToken);
        string? statementIndentation = LeadingWhitespace(text, statement);
        if (statementIndentation is null)
        {
            return null;
        }

        string? parameters = BuildParameterList(function, invoke, semanticModel);
        if (parameters is null)
        {
            return null;
        }

        bool isVarDeclaration = statement
            is LocalDeclarationStatementSyntax { Declaration.Type.IsVar: true };
        TextChange? typeChange = CreateVarTypeChange(
            statement,
            function,
            delegateType,
            semanticModel);
        if (isVarDeclaration && typeChange is null)
        {
            return null;
        }

        string newLine = text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";
        string name = SuggestName(statement);
        if (!IsNameAvailable(statement, name))
        {
            return null;
        }

        string returnType = invoke.ReturnType
            .ToMinimalDisplayString(semanticModel, function.SpanStart);

        var declaration = new StringBuilder();
        declaration
            .Append(statementIndentation)
            .Append(function.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword) ? "async " : string.Empty)
            .Append(returnType)
            .Append(' ')
            .Append(name)
            .Append('(')
            .Append(parameters)
            .Append(')')
            .Append(newLine)
            .Append(statementIndentation)
            .Append('{')
            .Append(newLine);

        string innerText = text.ToString(
            TextSpan.FromBounds(
                body.OpenBraceToken.Span.End,
                body.CloseBraceToken.SpanStart));
        foreach (string bodyLine in NormalizeBody(innerText))
        {
            declaration.Append(bodyLine).Append(newLine);
        }

        declaration
            .Append(statementIndentation)
            .Append('}');

        var changes = new List<TextChange>
        {
            new(function.Span, name),
            new(
                new TextSpan(statement.Span.End, 0),
                newLine + declaration.ToString()),
        };
        if (typeChange is not null)
        {
            changes.Add(typeChange.Value);
        }

        changes.Sort(static (left, right) => left.Span.Start.CompareTo(right.Span.Start));
        return new Conversion(name, changes);
    }

    private static string? BuildParameterList(
        AnonymousFunctionExpressionSyntax function,
        IMethodSymbol invoke,
        SemanticModel semanticModel)
    {
        List<string> declaredNames = function switch
        {
            ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized.ParameterList
                .Parameters
                .Select(static parameter => parameter.Identifier.ValueText)
                .ToList(),
            SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.ValueText],
            AnonymousMethodExpressionSyntax anonymous => anonymous.ParameterList?.Parameters
                .Select(static parameter => parameter.Identifier.ValueText)
                .ToList()
                ?? [],
            _ => [],
        };

        if (declaredNames.Count > 0 && declaredNames.Count != invoke.Parameters.Length)
        {
            return null;
        }

        var parts = new List<string>(invoke.Parameters.Length);
        for (int index = 0; index < invoke.Parameters.Length; index++)
        {
            IParameterSymbol parameter = invoke.Parameters[index];
            string parameterName = declaredNames.Count > 0
                ? declaredNames[index]
                : parameter.Name;
            string parameterType = parameter.Type
                .ToMinimalDisplayString(semanticModel, function.SpanStart);
            string refKind = parameter.RefKind switch
            {
                RefKind.Ref => "ref ",
                RefKind.Out => "out ",
                RefKind.In => "in ",
                RefKind.RefReadOnlyParameter => "ref readonly ",
                _ => string.Empty,
            };

            parts.Add($"{refKind}{parameterType} {parameterName}");
        }

        return string.Join(", ", parts);
    }

    private static TextChange? CreateVarTypeChange(
        StatementSyntax statement,
        AnonymousFunctionExpressionSyntax function,
        INamedTypeSymbol delegateType,
        SemanticModel semanticModel)
    {
        if (statement
                is not LocalDeclarationStatementSyntax
                {
                    Declaration.Type.IsVar: true,
                } declaration
            || declaration.Declaration.Variables.Count is not 1
            || declaration.Declaration.Variables[0].Initializer?.Value != function)
        {
            return null;
        }

        string delegateTypeName = delegateType.ToMinimalDisplayString(
            semanticModel,
            declaration.Declaration.Type.SpanStart);
        return new TextChange(declaration.Declaration.Type.Span, delegateTypeName);
    }

    private static string SuggestName(StatementSyntax statement)
    {
        string? hint = statement switch
        {
            LocalDeclarationStatementSyntax { Declaration.Variables.Count: 1 } declaration
                => declaration.Declaration.Variables[0].Identifier.ValueText,
            ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }
                => (assignment.Left as IdentifierNameSyntax)?.Identifier.ValueText,
            _ => null,
        };

        if (hint is not { Length: > 0 })
        {
            return FallbackName;
        }

        return char.ToUpperInvariant(hint[0]) + hint[1..];
    }

    private static bool IsNameAvailable(StatementSyntax statement, string name)
    {
        // The declaration lands in the nearest enclosing member's body (method,
        // constructor, operator, accessor, property or field initializer), so
        // that whole member is the declaration space the new local function
        // enters. Lambdas and local functions deepen the scope but still inherit
        // every name declared around them.
        SyntaxNode? scope = null;
        for (SyntaxNode? node = statement; node is not null; node = node.Parent)
        {
            if (node is BaseMethodDeclarationSyntax
                or BasePropertyDeclarationSyntax
                or BaseFieldDeclarationSyntax)
            {
                scope = node;
            }
        }

        scope ??= statement.SyntaxTree.GetRoot();

        // Every parameter, local and local function in that space is checked,
        // including ones in nested lambdas, so the fix never shadows or collides
        // with an existing name.
        return !scope.DescendantNodes().Any(node => node switch
        {
            VariableDeclaratorSyntax variable => variable.Identifier.ValueText == name,
            LocalFunctionStatementSyntax localFunction => localFunction.Identifier.ValueText == name,
            SingleVariableDesignationSyntax designation => designation.Identifier.ValueText == name,
            ParameterSyntax parameter => parameter.Identifier.ValueText == name,
            _ => false,
        });
    }

    private static string? LeadingWhitespace(SourceText text, SyntaxNode node)
    {
        var line = text.Lines.GetLineFromPosition(node.SpanStart);
        int offset = node.SpanStart - line.Start;
        string prefix = line.ToString()[..offset];
        return prefix.All(static character => character is ' ' or '\t')
            ? prefix
            : null;
    }

    private static List<string> NormalizeBody(string innerText)
    {
        // The body keeps its own indentation: the statement that held the lambda
        // and the local function that replaces it sit at the same depth, so the
        // statements inside the braces are already at the right depth. Only the
        // blank lines around the braces are dropped.
        var body = innerText
            .Replace("\r\n", "\n")
            .Split('\n')
            .ToList();

        while (body.Count > 0 && body[0].Trim().Length is 0)
        {
            body.RemoveAt(0);
        }

        while (body.Count > 0 && body[body.Count - 1].Trim().Length is 0)
        {
            body.RemoveAt(body.Count - 1);
        }

        return body;
    }

    private sealed record Conversion(string Name, IReadOnlyList<TextChange> Changes);
}

