// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Diagnostics.CodeAnalysis;
using Fixalis.Analyzers.DiagnosticHelpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Fixalis.Tests.Analyzers.DiagnosticHelpers;

public sealed class NodeSpanHelpersTests
{
    [StringSyntax(LanguageNames.CSharp)]
    private const string InvocationSource = """
        class C
        {
            void M()
            {
                obj.Method(1);
                global::Method();
                obj?.Method();
                Method();
            }
        }
        """;

    [Test]
    public async Task Invocation_MemberAccess_SpansNameAndArguments()
    {
        var tree = CSharpSyntaxTree.ParseText(InvocationSource);
        var invocation = tree.GetRoot().DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .First(static s => s.Expression is MemberAccessExpressionSyntax);

        var location = invocation.GetInvocationOnlyLocation();
        var memberAccess = (MemberAccessExpressionSyntax)invocation.Expression;

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(memberAccess.Name.SpanStart, invocation.ArgumentList.Span.End));
    }

    [Test]
    public async Task Invocation_AliasQualifiedName_SpansNameAndArguments()
    {
        var tree = CSharpSyntaxTree.ParseText(InvocationSource);
        var invocation = tree.GetRoot().DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .First(static s => s.Expression is AliasQualifiedNameSyntax);

        var location = invocation.GetInvocationOnlyLocation();
        var alias = (AliasQualifiedNameSyntax)invocation.Expression;

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(alias.Name.SpanStart, invocation.ArgumentList.Span.End));
    }

    [Test]
    public async Task Invocation_MemberBinding_SpansNameAndArguments()
    {
        var tree = CSharpSyntaxTree.ParseText(InvocationSource);
        var invocation = tree.GetRoot().DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .First(static s => s.Expression is MemberBindingExpressionSyntax);

        var location = invocation.GetInvocationOnlyLocation();
        var binding = (MemberBindingExpressionSyntax)invocation.Expression;

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(binding.Name.SpanStart, invocation.ArgumentList.Span.End));
    }

    [Test]
    public async Task Invocation_SimpleIdentifier_SpansWholeInvocation()
    {
        var tree = CSharpSyntaxTree.ParseText(InvocationSource);
        var invocation = tree.GetRoot().DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .First(static s => s.Expression is IdentifierNameSyntax);

        var location = invocation.GetInvocationOnlyLocation();

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(invocation.Expression.SpanStart, invocation.ArgumentList.Span.End));
    }

    [Test]
    public async Task NonInvocation_UsesFullNodeSpan()
    {
        var tree = CSharpSyntaxTree.ParseText("class C { }");
        var declaration = tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().Single();

        var location = declaration.GetInvocationOnlyLocation();

        await Assert.That(location.SourceSpan).IsEqualTo(declaration.Span);
    }

    [Test]
    public async Task MethodSignature_WithModifiers_IncludesModifiers()
    {
        var tree = CSharpSyntaxTree.ParseText("class C { public static void M(int x) { } }");
        var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single();

        var location = method.GetDeclarationSignatureOnlyLocation(includeModifiers: true);

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(method.Modifiers.First().SpanStart, method.ParameterList.Span.End));
    }

    [Test]
    public async Task MethodSignature_WithoutModifiers_StartsAtReturnType()
    {
        var tree = CSharpSyntaxTree.ParseText("class C { public static void M(int x) { } }");
        var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single();

        var location = method.GetDeclarationSignatureOnlyLocation(includeModifiers: false);

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(method.ReturnType.SpanStart, method.ParameterList.Span.End));
    }

    [Test]
    public async Task MethodSignature_WithoutAnyModifiers_StartsAtReturnType()
    {
        var tree = CSharpSyntaxTree.ParseText("class C { void M(int x) { } }");
        var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single();

        var location = method.GetDeclarationSignatureOnlyLocation(includeModifiers: true);

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(method.ReturnType.SpanStart, method.ParameterList.Span.End));
    }

    [Test]
    public async Task PropertySignature_SpansTypeAndIdentifier()
    {
        var tree = CSharpSyntaxTree.ParseText("class C { public int P => 0; }");
        var property = tree.GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>().Single();

        var location = property.GetDeclarationSignatureOnlyLocation(includeModifiers: true);

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(property.Modifiers.First().SpanStart, property.Identifier.Span.End));
    }

    [Test]
    public async Task IndexerSignature_SpansTypeAndParameterList()
    {
        var tree = CSharpSyntaxTree.ParseText("class C { public int this[int i] => 0; }");
        var indexer = tree.GetRoot().DescendantNodes().OfType<IndexerDeclarationSyntax>().Single();

        var location = indexer.GetDeclarationSignatureOnlyLocation(includeModifiers: true);

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(indexer.Modifiers.First().SpanStart, indexer.ParameterList.Span.End));
    }

    [Test]
    public async Task EventSignature_SpansTypeAndIdentifier()
    {
        var tree = CSharpSyntaxTree.ParseText(
            "class C { public event System.Action E { add { } remove { } } }");
        var eventDeclaration = tree.GetRoot().DescendantNodes().OfType<EventDeclarationSyntax>().Single();

        var location = eventDeclaration.GetDeclarationSignatureOnlyLocation(includeModifiers: true);

        await Assert.That(location.SourceSpan).IsEqualTo(
            TextSpan.FromBounds(eventDeclaration.Modifiers.First().SpanStart, eventDeclaration.Identifier.Span.End));
    }

    [Test]
    public async Task NonDeclaration_UsesFullNodeSpan()
    {
        var tree = CSharpSyntaxTree.ParseText("class C { }");
        var declaration = tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().Single();

        var location = declaration.GetDeclarationSignatureOnlyLocation(includeModifiers: true);

        await Assert.That(location.SourceSpan).IsEqualTo(declaration.Span);
    }
}

