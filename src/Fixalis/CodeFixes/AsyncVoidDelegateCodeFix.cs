// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;

namespace Fixalis.CodeFixes;

// FXL0106 says an async body was passed to a call that cannot await it. Both
// actions replace the call with a form that does await:
//  - sequential: project every item into its task with Select, materialize the
//    projection into a list, then await them all;
//  - parallel: hand the body to Parallel.ForEachAsync, which awaits it.
// Neither action invents a result. When the body is not a single awaited
// expression, or the statement sits in a context where 'await' is illegal, no
// action is offered.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AsyncVoidDelegateCodeFix))]
public sealed class AsyncVoidDelegateCodeFix
    : CodeFixProvider
{
    public const string SequentialEquivalenceKey
        = nameof(AsyncVoidDelegateCodeFix) + ".Sequential";

    public const string ParallelEquivalenceKey
        = nameof(AsyncVoidDelegateCodeFix) + ".Parallel";

    private const string TasksNamespace = "System.Threading.Tasks";
    private const string LinqNamespace = "System.Linq";
    private const string CancellationTokenMetadataName
        = "System.Threading.CancellationToken";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0106"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        var text = await context.Document.GetTextAsync(context.CancellationToken);

        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var function = root
                .FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
                .FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>();

            if (function is null
                || function.FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { } invocation
                || invocation.FirstAncestorOrSelf<ExpressionStatementSyntax>() is not { } statement
                || statement.Parent is not BlockSyntax
                || !IsInAsyncContext(statement)
                || !TryGetTarget(invocation, out var collection, out var bodyParameter)
                || GetAwaitedExpression(function) is not { } awaited)
            {
                continue;
            }

            var indentation = GetIndentation(text, statement.SpanStart);
            if (indentation is null)
            {
                continue;
            }

            string collectionText = collection.ToString();
            string awaitedText = awaited.ToString();
            string tasksVariable = TaskListName(semanticModel, statement, statement.SpanStart);
            bool needsLinqUsing = !IsLinqInScope(semanticModel);
            bool passToken = semanticModel.GetSymbolInfo(awaited, context.CancellationToken)
                .Symbol is IMethodSymbol method
                && HasUnsuppliedCancellationToken(method, awaited);

            string awaitedWithToken = passToken
                ? AddTokenArgument(awaited)
                : awaitedText;

            string newLine = text.ToString().Contains("\r\n", StringComparison.Ordinal)
                ? "\r\n"
                : "\n";

            // The original leading whitespace stays in the document because the
            // change starts at the statement, so only the continuation line
            // carries the indentation.
            // The projection is materialized with ToList so the returned tasks
            // (and, for a Task<T> body, their values) can be observed again
            // without re-enumerating the projection and re-running the bodies.
            string sequential = string.Join(
                newLine,
                $"var {tasksVariable} = {collectionText}.Select({bodyParameter} => {awaitedText}).ToList();",
                $"{indentation}await Task.WhenAll({tasksVariable});");

            string parallel = $"await Parallel.ForEachAsync({collectionText}, async ({bodyParameter}, cancellationToken) => await {awaitedWithToken});";

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Collect the tasks and await them in order",
                    cancellationToken => ApplyAsync(
                        context.Document,
                        statement.Span,
                        sequential,
                        ensureLinqUsing: needsLinqUsing,
                        cancellationToken),
                    SequentialEquivalenceKey),
                diagnostic);

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Run the bodies with Parallel.ForEachAsync",
                    cancellationToken => ApplyAsync(
                        context.Document,
                        statement.Span,
                        parallel,
                        ensureLinqUsing: false,
                        cancellationToken),
                    ParallelEquivalenceKey),
                diagnostic);
        }
    }

    private static bool IsInAsyncContext(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                case MethodDeclarationSyntax method:
                    return method.Modifiers.Any(SyntaxKind.AsyncKeyword);

                case LocalFunctionStatementSyntax localFunction:
                    return localFunction.Modifiers.Any(SyntaxKind.AsyncKeyword);

                case AnonymousFunctionExpressionSyntax anonymousFunction:
                    return anonymousFunction.Modifiers.Any(SyntaxKind.AsyncKeyword);

                case AccessorDeclarationSyntax:
                case BaseTypeDeclarationSyntax:
                    return false;
            }
        }

        return false;
    }

    private static bool TryGetTarget(
        InvocationExpressionSyntax invocation,
        out ExpressionSyntax collection,
        out string bodyParameter)
    {
        collection = null!;
        bodyParameter = null!;

        if (invocation.Expression is not MemberAccessExpressionSyntax
            {
                Name.Identifier.ValueText: "ForEach",
            } access)
        {
            return false;
        }

        bool isStaticForEach = access.Expression is IdentifierNameSyntax
            {
                Identifier.ValueText: "Array" or "Parallel",
            };

        if (isStaticForEach)
        {
            if (invocation.ArgumentList.Arguments.Count != 2
                || invocation.ArgumentList.Arguments[1].Expression
                    is not AnonymousFunctionExpressionSyntax)
            {
                return false;
            }

            collection = invocation.ArgumentList.Arguments[0].Expression;
        }
        else
        {
            if (invocation.ArgumentList.Arguments.Count != 1
                || invocation.ArgumentList.Arguments[0].Expression
                    is not AnonymousFunctionExpressionSyntax)
            {
                return false;
            }

            collection = access.Expression;
        }

        if (collection is not (IdentifierNameSyntax
            or MemberAccessExpressionSyntax
            or ElementAccessExpressionSyntax
            or InvocationExpressionSyntax))
        {
            return false;
        }

        var function = (AnonymousFunctionExpressionSyntax)invocation.ArgumentList
            .Arguments[isStaticForEach ? 1 : 0].Expression;

        var parameter = function switch
        {
            SimpleLambdaExpressionSyntax simple => simple.Parameter,
            ParenthesizedLambdaExpressionSyntax parenthesized
                => parenthesized.ParameterList.Parameters.FirstOrDefault(),
            _ => null,
        };

        if (parameter is null)
        {
            return false;
        }

        bodyParameter = parameter.Identifier.ValueText;
        return bodyParameter.Length > 0;
    }

    private static ExpressionSyntax? GetAwaitedExpression(
        AnonymousFunctionExpressionSyntax function)
    {
        if (function.ExpressionBody is AwaitExpressionSyntax awaited)
        {
            return awaited.Expression;
        }

        if (function.Block is not { Statements: [ExpressionStatementSyntax
            {
                Expression: AwaitExpressionSyntax awaitedStatement,
            }] })
        {
            return null;
        }

        return awaitedStatement.Expression;
    }

    private static bool HasUnsuppliedCancellationToken(
        IMethodSymbol method,
        ExpressionSyntax expression)
    {
        if (expression is not InvocationExpressionSyntax invocation)
        {
            return false;
        }

        if (invocation.ArgumentList.Arguments.Count != method.Parameters.Length - 1)
        {
            return false;
        }

        return method.Parameters.Any(parameter =>
            parameter.Type.ToDisplayString() == CancellationTokenMetadataName);
    }

    private static string AddTokenArgument(ExpressionSyntax expression)
    {
        if (expression is not InvocationExpressionSyntax invocation)
        {
            return expression.ToString();
        }

        string arguments = string.Join(
            ", ",
            invocation.ArgumentList.Arguments.Select(argument => argument.ToString()));

        return $"{invocation.Expression}({arguments}, cancellationToken)";
    }

    // Linq is in scope when the compilation references Enumerable and a using
    // directive imports it, whether that directive sits in this file, in its
    // namespace, or in a global using of any tree of the compilation (the
    // generated one from <ImplicitUsings> included). Scanning the file alone
    // would add a second using over a global one.
    private static bool IsLinqInScope(SemanticModel semanticModel)
    {
        if (semanticModel.Compilation.GetTypeByMetadataName("System.Linq.Enumerable") is null)
        {
            return false;
        }

        foreach (var tree in semanticModel.Compilation.SyntaxTrees)
        {
            if (tree.GetRoot() is not CompilationUnitSyntax unit)
            {
                continue;
            }

            if (unit.Usings.Any(ImportsLinq))
            {
                return true;
            }

            foreach (var declaration in unit.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>())
            {
                if (declaration.Usings.Any(ImportsLinq))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool ImportsLinq(UsingDirectiveSyntax directive)
    {
        // An alias does not put the extension methods in scope, and a static using
        // of Enumerable only allows the static call form, not collection.Select.
        if (directive.Alias is not null || directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword))
        {
            return false;
        }

        return directive.Name?.ToFullString().Trim() == LinqNamespace;
    }

    // The local the rewrite declares. A batch is computed against one tree, so a
    // name cannot come from what the other fixes will declare: the ordinal among
    // this block's rewritable statements decides it instead, and a name the code
    // already uses moves to the next free one.
    private static string TaskListName(
        SemanticModel semanticModel,
        ExpressionStatementSyntax statement,
        int position)
    {
        int ordinal = 0;
        if (statement.Parent is BlockSyntax block)
        {
            foreach (var sibling in block.Statements)
            {
                if (sibling == statement)
                {
                    break;
                }

                if (IsAwaitableForEach(sibling))
                {
                    ordinal++;
                }
            }
        }

        string baseName = ordinal == 0 ? "tasks" : "tasks" + (ordinal + 1);
        string name = baseName;
        for (int suffix = 2; semanticModel.LookupSymbols(position, name: name).Length > 0; suffix++)
        {
            name = baseName + suffix;
        }

        return name;
    }

    // The shape the sequential rewrite replaces, matched syntactically so the
    // ordinal does not depend on a second semantic pass.
    private static bool IsAwaitableForEach(StatementSyntax statement)
    {
        return statement is ExpressionStatementSyntax
        {
            Expression: InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ForEach" },
                ArgumentList.Arguments: var arguments,
            },
        }
            && arguments.Any(argument =>
                argument.Expression is AnonymousFunctionExpressionSyntax function
                && function.Modifiers.Any(SyntaxKind.AsyncKeyword));
    }

    private static string? GetIndentation(SourceText text, int position)
    {
        var line = text.Lines.GetLineFromPosition(position);
        string before = text.ToString(TextSpan.FromBounds(line.Start, position));

        return before.Trim().Length is 0 ? before : null;
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        TextSpan statementSpan,
        string replacement,
        bool ensureLinqUsing,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken);
        var documentWithText = document.WithText(
            text.WithChanges(new TextChange(statementSpan, replacement)));

        var root = await documentWithText.GetSyntaxRootAsync(cancellationToken);
        if (root is not CompilationUnitSyntax unit)
        {
            return documentWithText;
        }

        var newUnit = EnsureUsingDirective(unit, TasksNamespace);

        if (ensureLinqUsing)
        {
            newUnit = EnsureUsingDirective(newUnit, LinqNamespace);
        }

        return newUnit == unit
            ? documentWithText
            : documentWithText.WithSyntaxRoot(newUnit);
    }

    private static CompilationUnitSyntax EnsureUsingDirective(
        CompilationUnitSyntax unit,
        string @namespace)
    {
        foreach (var directive in unit.Usings)
        {
            if (directive.Name?.ToFullString().Trim() == @namespace)
            {
                return unit;
            }
        }

        string newLine = unit.ToFullString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";

        var newDirective = SyntaxFactory.UsingDirective(
                SyntaxFactory.ParseName(@namespace))
            .WithTrailingTrivia(
                unit.Usings.Count > 0
                    ? SyntaxFactory.TriviaList(SyntaxFactory.EndOfLine(newLine))
                    : SyntaxFactory.TriviaList(
                        SyntaxFactory.EndOfLine(newLine),
                        SyntaxFactory.EndOfLine(newLine)));

        return unit.Usings.Count == 0
            ? unit.WithUsings(SyntaxFactory.SingletonList(newDirective))
            : unit.WithUsings(unit.Usings.Add(newDirective));
    }
}

