// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Tests.Utilities;

public sealed class RemoveModifiersExtensionsTests
{
    [Test]
    public async Task RemoveModifier_Method_RemovesPresentModifierAndKeepsTrivia()
    {
        var method = ParseSingle<MethodDeclarationSyntax>(
            """
            class C
            {
                // leading
                static public void M() { }
            }
            """);

        var result = method.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result.Modifiers.Any(SyntaxKind.StaticKeyword)).IsFalse();
        await Assert.That(result.Modifiers.Any(SyntaxKind.PublicKeyword)).IsTrue();
        await Assert.That(result.ToFullString()).Contains("// leading");
    }

    [Test]
    public async Task RemoveModifier_Method_OnlyModifierMovesTriviaToNode()
    {
        var method = ParseSingle<MethodDeclarationSyntax>(
            """
            class C
            {
                /* leading */
                static /* trailing */ void M() { }
            }
            """);

        var result = method.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result.Modifiers.Any(SyntaxKind.StaticKeyword)).IsFalse();
        await Assert.That(result.ToFullString()).Contains("/* leading */");
    }

    [Test]
    public async Task RemoveModifier_Method_AbsentModifierReturnsSameNode()
    {
        var method = ParseSingle<MethodDeclarationSyntax>(
            "class C { public async Task M() { } }");

        var result = method.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result).IsSameReferenceAs(method);
    }

    [Test]
    public async Task RemoveModifier_LocalFunction_RemovesStatic()
    {
        var localFunction = ParseSingle<LocalFunctionStatementSyntax>(
            "class C { void M() { static int F() => 1; } }");

        var result = localFunction.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result.Modifiers.Any(SyntaxKind.StaticKeyword)).IsFalse();
    }

    [Test]
    public async Task RemoveModifier_LocalFunction_AbsentModifierReturnsSameNode()
    {
        var localFunction = ParseSingle<LocalFunctionStatementSyntax>(
            "class C { void M() { int F() => 1; } }");

        await Assert.That(localFunction.RemoveModifier(SyntaxKind.StaticKeyword))
            .IsSameReferenceAs(localFunction);
    }

    [Test]
    public async Task RemoveModifier_SimpleLambda_RemovesStatic()
    {
        var lambda = ParseSingle<SimpleLambdaExpressionSyntax>(
            "class C { System.Func<int, int> F = static x => x; }");

        var result = lambda.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result.Modifiers.Any(SyntaxKind.StaticKeyword)).IsFalse();
    }

    [Test]
    public async Task RemoveModifier_SimpleLambda_AbsentModifierReturnsSameNode()
    {
        var lambda = ParseSingle<SimpleLambdaExpressionSyntax>(
            "class C { System.Func<int, int> F = x => x; }");

        await Assert.That(lambda.RemoveModifier(SyntaxKind.StaticKeyword)).IsSameReferenceAs(lambda);
    }

    [Test]
    public async Task RemoveModifier_ParenthesizedLambda_RemovesStatic()
    {
        var lambda = ParseSingle<ParenthesizedLambdaExpressionSyntax>(
            "class C { System.Func<int, int> F = static (x) => x; }");

        var result = lambda.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result.Modifiers.Any(SyntaxKind.StaticKeyword)).IsFalse();
    }

    [Test]
    public async Task RemoveModifier_ParenthesizedLambda_AbsentModifierReturnsSameNode()
    {
        var lambda = ParseSingle<ParenthesizedLambdaExpressionSyntax>(
            "class C { System.Func<int, int> F = (x) => x; }");

        await Assert.That(lambda.RemoveModifier(SyntaxKind.StaticKeyword)).IsSameReferenceAs(lambda);
    }

    [Test]
    public async Task RemoveModifier_AnonymousMethod_RemovesStatic()
    {
        var method = ParseSingle<AnonymousMethodExpressionSyntax>(
            "class C { System.Func<int, int> F = static delegate (int x) { return x; }; }");

        var result = method.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result.Modifiers.Any(SyntaxKind.StaticKeyword)).IsFalse();
    }

    [Test]
    public async Task RemoveModifier_AnonymousMethod_AbsentModifierReturnsSameNode()
    {
        var method = ParseSingle<AnonymousMethodExpressionSyntax>(
            "class C { System.Func<int, int> F = delegate (int x) { return x; }; }");

        await Assert.That(method.RemoveModifier(SyntaxKind.StaticKeyword)).IsSameReferenceAs(method);
    }

    [Test]
    public async Task RemoveModifier_Property_RemovesStatic()
    {
        var property = ParseSingle<BasePropertyDeclarationSyntax>(
            "class C { static int P => 1; }");

        var result = property.RemoveModifier(SyntaxKind.StaticKeyword);

        await Assert.That(result.Modifiers.Any(SyntaxKind.StaticKeyword)).IsFalse();
    }

    [Test]
    public async Task RemoveModifier_Property_AbsentModifierReturnsSameNode()
    {
        var property = ParseSingle<BasePropertyDeclarationSyntax>(
            "class C { int P => 1; }");

        await Assert.That(property.RemoveModifier(SyntaxKind.StaticKeyword)).IsSameReferenceAs(property);
    }

    [Test]
    public async Task SyntaxWithTriviaBank_ImplicitConversionWrapsSyntax()
    {
        var modifiers = SyntaxFactory.TokenList(
            SyntaxFactory.Token(SyntaxKind.PublicKeyword));

        SyntaxWithTriviaBank<SyntaxTokenList> bank = modifiers;

        await Assert.That(bank.Syntax).IsEqualTo(modifiers);
    }

    private static TSyntax ParseSingle<TSyntax>(string source)
        where TSyntax : SyntaxNode
    {
        return CSharpSyntaxTree.ParseText(source)
            .GetRoot()
            .DescendantNodes()
            .OfType<TSyntax>()
            .Single();
    }
}

