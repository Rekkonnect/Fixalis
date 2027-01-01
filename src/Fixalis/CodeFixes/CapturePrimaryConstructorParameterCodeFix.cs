// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;
using System.Composition;
using System.Globalization;

namespace Fixalis.CodeFixes;

/// <summary>
/// Captures a primary constructor parameter in the type's own storage and
/// rewrites every read of the parameter. A parameter read only by
/// expression-bodied properties becomes a getter-only auto-property on each of
/// them (<c>public int Value { get; } = value;</c>), which stores the value
/// without a field the reader has to follow. Every other shape gets the readonly
/// field. One action edits the whole type, so the fix-all is single-only.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CapturePrimaryConstructorParameterCodeFix))]
public sealed class CapturePrimaryConstructorParameterCodeFix
    : CodeFixProvider
{
    public const string EquivalenceKey = nameof(CapturePrimaryConstructorParameterCodeFix);

    public const string FieldTitleFormat = "Capture '{0}' in the field '{1}'";

    public const string PropertyTitleFormat = "Capture '{0}' in the property initializer";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0097"];

    public override FixAllProvider? GetFixAllProvider() => null;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var identifier = root?
            .FindNode(context.Span)
            .FirstAncestorOrSelf<IdentifierNameSyntax>();

        if (identifier is null
            || identifier.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } declaration
            || declaration.ParameterList is null)
        {
            return;
        }

        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken);
        if (semanticModel?.GetSymbolInfo(identifier, context.CancellationToken).Symbol
            is not IParameterSymbol parameter)
        {
            return;
        }

        if (semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken)
            is not INamedTypeSymbol type
            || !SymbolEqualityComparer.Default.Equals(
                parameter.ContainingSymbol?.ContainingType, type))
        {
            return;
        }

        var reads = PrimaryConstructorCaptureAnalyzer
            .FindCapturedReads(declaration, parameter, semanticModel, context.CancellationToken)
            .ToList();
        if (reads.Count == 0)
        {
            return;
        }

        var properties = ExpressionBodiedProperties(declaration, reads);
        if (properties is not null)
        {
            string propertyTitle = string.Format(
                CultureInfo.InvariantCulture,
                PropertyTitleFormat,
                parameter.Name);

            context.RegisterCodeFix(
                CodeAction.Create(
                    propertyTitle,
                    cancellationToken => CaptureInPropertiesAsync(
                        context.Document,
                        declaration,
                        parameter.Name,
                        properties,
                        cancellationToken),
                    EquivalenceKey),
                context.Diagnostics);
            return;
        }

        string fieldName = "_" + parameter.Name;
        if (HasMemberNamed(declaration, fieldName))
        {
            return;
        }

        var parameterSyntax = declaration.ParameterList.Parameters
            .FirstOrDefault(p => p.Identifier.ValueText == parameter.Name);

        if (parameterSyntax?.Type is null)
        {
            return;
        }

        string typeText = parameterSyntax.Type.ToString();
        string title = string.Format(
            CultureInfo.InvariantCulture,
            FieldTitleFormat,
            parameter.Name,
            fieldName);

        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken => CaptureInFieldAsync(
                    context.Document,
                    declaration,
                    parameter.Name,
                    reads,
                    fieldName,
                    typeText,
                    cancellationToken),
                EquivalenceKey),
            context.Diagnostics);
    }

    private static bool HasMemberNamed(TypeDeclarationSyntax declaration, string name)
    {
        return declaration.Members.Any(member => member switch
        {
            FieldDeclarationSyntax field => field.Declaration.Variables
                .Any(variable => variable.Identifier.ValueText == name),
            PropertyDeclarationSyntax property => property.Identifier.ValueText == name,
            MethodDeclarationSyntax method => method.Identifier.ValueText == name,
            _ => false,
        });
    }

    // The auto-property form applies when every read of the parameter is exactly
    // the body of an expression-bodied property. Any other read, such as one
    // inside a larger expression, keeps the field, which can serve every read.
    private static List<PropertyDeclarationSyntax>? ExpressionBodiedProperties(
        TypeDeclarationSyntax declaration,
        List<IdentifierNameSyntax> reads)
    {
        var properties = new List<PropertyDeclarationSyntax>();

        foreach (var read in reads)
        {
            if (read.Parent is not ArrowExpressionClauseSyntax
                {
                    Parent: PropertyDeclarationSyntax property,
                }
                || !declaration.Members.Contains(property)
                || property.AttributeLists.Count > 0
                || property.ExplicitInterfaceSpecifier is not null
                || properties.Contains(property))
            {
                return null;
            }

            properties.Add(property);
        }

        return properties;
    }

    private static async Task<Document> CaptureInPropertiesAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        string parameterName,
        List<PropertyDeclarationSyntax> properties,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var rewritten = declaration.ReplaceNodes(
            properties,
            (original, _) => BuildAutoProperty(original, parameterName)
                .WithTriviaFrom(original));

        return document.WithSyntaxRoot(root.ReplaceNode(declaration, rewritten));
    }

    private static PropertyDeclarationSyntax BuildAutoProperty(
        PropertyDeclarationSyntax property,
        string parameterName)
    {
        string modifiers = string.Join(
            " ",
            property.Modifiers.Select(static token => token.Text));
        string prefix = modifiers.Length == 0 ? string.Empty : modifiers + " ";

        return (PropertyDeclarationSyntax)SyntaxFactory
            .ParseMemberDeclaration(
                $"{prefix}{property.Type.WithoutTrivia()} {property.Identifier.ValueText} {{ get; }} = {parameterName};")!;
    }

    private static async Task<Document> CaptureInFieldAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        string parameterName,
        List<IdentifierNameSyntax> reads,
        string fieldName,
        string typeText,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var rewritten = declaration.ReplaceNodes(
            reads,
            (original, _) => SyntaxFactory
                .IdentifierName(fieldName)
                .WithTriviaFrom(original));

        var firstMember = declaration.Members[0];
        SyntaxTrivia indentation = firstMember
            .GetLeadingTrivia()
            .LastOrDefault(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));

        var text = await document.GetTextAsync(cancellationToken);
        string newLine = text.ToString().Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : "\n";

        var field = SyntaxFactory
            .ParseMemberDeclaration(
                $"private readonly {typeText} {fieldName} = {parameterName};")!
            .WithLeadingTrivia(indentation)
            .WithTrailingTrivia(SyntaxFactory.ParseTrailingTrivia(newLine));

        var replaced = rewritten.WithMembers(
            rewritten.Members.Insert(0, field));

        return document.WithSyntaxRoot(root.ReplaceNode(declaration, replaced));
    }
}

