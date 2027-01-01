// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Globalization;

namespace Fixalis.CodeFixes;

// CS8425 says an async iterator takes a CancellationToken parameter that no
// [EnumeratorCancellation] attribute decorates, so the token supplied to
// GetAsyncEnumerator is dropped. This fix decorates that parameter and imports
// System.Runtime.CompilerServices when the simple name does not bind. An
// iterator with several token parameters offers no action: CS8426 allows one
// attribute, and choosing which token to forward is a design decision, not a
// mechanical edit.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(EnumeratorCancellationCodeFix))]
public sealed class EnumeratorCancellationCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(EnumeratorCancellationCodeFix);

    public const string TitleFormat = "Add [EnumeratorCancellation] to '{0}'";

    private const string AttributeName = "EnumeratorCancellation";
    private const string AttributeMetadataName
        = "System.Runtime.CompilerServices.EnumeratorCancellationAttribute";
    private const string AttributeNamespace = "System.Runtime.CompilerServices";
    private const string CancellationTokenMetadataName = "System.Threading.CancellationToken";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["CS8425"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);

        if (root is null
            || semanticModel is null
            || semanticModel.Compilation.GetTypeByMetadataName(AttributeMetadataName) is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            if (FindTokenParameter(diagnostic, root, semanticModel, context.CancellationToken)
                is not { } parameter)
            {
                continue;
            }

            string title = string.Format(
                CultureInfo.InvariantCulture,
                TitleFormat,
                parameter.Identifier.ValueText);

            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    cancellationToken => ApplyAsync(
                        context.Document,
                        parameter.Span,
                        cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }

    private static ParameterSyntax? FindTokenParameter(
        Diagnostic diagnostic,
        SyntaxNode root,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

        // The nearest method-like declaration owns the parameter. Asking for a
        // MethodDeclarationSyntax first would skip past a local function to the
        // enclosing method and decorate the wrong parameter.
        ParameterListSyntax? parameterList = null;

        for (var current = node; current is not null; current = current.Parent)
        {
            if (current is MethodDeclarationSyntax method)
            {
                parameterList = method.ParameterList;
                break;
            }

            if (current is LocalFunctionStatementSyntax localFunction)
            {
                parameterList = localFunction.ParameterList;
                break;
            }
        }

        if (parameterList is null)
        {
            return null;
        }

        ParameterSyntax? token = null;

        foreach (var parameter in parameterList.Parameters)
        {
            // CS8425 is reported only when no token parameter carries the
            // attribute (a decorated parameter among several silences it), so
            // there is no already-decorated case to skip.
            if (semanticModel.GetDeclaredSymbol(parameter, cancellationToken)
                    is not IParameterSymbol symbol
                || symbol.Type.ToDisplayString() != CancellationTokenMetadataName)
            {
                continue;
            }

            if (token is not null)
            {
                return null;
            }

            token = parameter;
        }

        return token;
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        TextSpan parameterSpan,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken);

        if (root is null || semanticModel is null)
        {
            return document;
        }

        var parameter = root
            .FindNode(parameterSpan, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<ParameterSyntax>();

        if (parameter is null)
        {
            return document;
        }

        var annotated = parameter.WithAttributeLists(
            parameter.AttributeLists.Add(
                SyntaxFactory.AttributeList(
                        SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.Attribute(
                                SyntaxFactory.IdentifierName(AttributeName))))
                    .WithTrailingTrivia(SyntaxFactory.Space)));

        var newRoot = root.ReplaceNode(parameter, annotated);

        if (!BindsBySimpleName(semanticModel, parameter.SpanStart))
        {
            newRoot = EnsureUsingDirective((CompilationUnitSyntax)newRoot);
        }

        return document.WithSyntaxRoot(newRoot);
    }

    private static bool BindsBySimpleName(SemanticModel semanticModel, int position)
        => semanticModel
            .LookupNamespacesAndTypes(position, name: AttributeName)
            .Any(static symbol => symbol.ToDisplayString() == AttributeMetadataName);

    private static CompilationUnitSyntax EnsureUsingDirective(CompilationUnitSyntax unit)
    {
        foreach (var directive in unit.Usings)
        {
            if (directive.Name?.ToFullString().Trim() == AttributeNamespace)
            {
                return unit;
            }
        }

        string newLine = unit.ToFullString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";

        var newDirective = SyntaxFactory.UsingDirective(
                SyntaxFactory.ParseName(AttributeNamespace))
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

