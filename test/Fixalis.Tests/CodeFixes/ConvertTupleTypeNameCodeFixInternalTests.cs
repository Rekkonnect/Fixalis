// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using System.Reflection;
using Fixalis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Tests.CodeFixes;

/// <summary>
/// White-box tests for the tuple-type builder. The analyzer reports arity-one
/// ValueTuple names, but there is no tuple syntax for one element, so the fix
/// declines and the public code-fix harness cannot express that branch.
/// </summary>
public sealed class ConvertTupleTypeNameCodeFixInternalTests
{
    [Test]
    public async Task OneArityValueTuple_Declines()
    {
        var genericName = ParseGenericName("ValueTuple<int>");

        await Assert.That(InvokeTryBuildTupleType(genericName)).IsFalse();
    }

    [Test]
    public async Task TwoArityValueTuple_Succeeds()
    {
        var genericName = ParseGenericName("ValueTuple<int, string>");

        await Assert.That(InvokeTryBuildTupleType(genericName)).IsTrue();
    }

    private static GenericNameSyntax ParseGenericName(string type)
    {
        var tree = CSharpSyntaxTree.ParseText(
            $"class C {{ {type} Field; }}");
        return tree.GetRoot()
            .DescendantNodes()
            .OfType<GenericNameSyntax>()
            .Single();
    }

    private static bool InvokeTryBuildTupleType(GenericNameSyntax genericName)
    {
        var method = typeof(ConvertTupleTypeNameCodeFix).GetMethod(
            "TryBuildTupleType",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        object?[] arguments = [genericName, null];
        return (bool)method.Invoke(null, arguments)!;
    }
}

