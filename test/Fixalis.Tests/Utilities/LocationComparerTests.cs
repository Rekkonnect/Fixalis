// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Fixalis.Tests.Utilities;

public sealed class LocationComparerTests
{
    private static readonly LocationComparer _comparer = new();

    [Test]
    public async Task Compare_SameLocation_ReturnsZero()
    {
        var tree = CSharpSyntaxTree.ParseText("class A { }", path: "A.cs");
        var location = tree.GetRoot().DescendantNodes().First().GetLocation();

        await Assert.That(_comparer.Compare(location, location)).IsEqualTo(0);
    }

    [Test]
    public async Task Compare_DifferentPaths_ComparesPaths()
    {
        var first = ParseLocation("class A { }", "A.cs");
        var second = ParseLocation("class B { }", "B.cs");

        await Assert.That(_comparer.Compare(first, second)).IsLessThan(0);
        await Assert.That(_comparer.Compare(second, first)).IsGreaterThan(0);
    }

    [Test]
    public async Task Compare_SamePath_ComparesSpans()
    {
        var tree = CSharpSyntaxTree.ParseText("class A { int x; int y; }", path: "A.cs");
        var nodes = tree.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.VariableDeclaratorSyntax>().ToArray();
        var first = nodes[0].GetLocation();
        var second = nodes[1].GetLocation();

        await Assert.That(_comparer.Compare(first, second)).IsLessThan(0);
    }

    [Test]
    public async Task Compare_WithoutSourceTree_UsesEmptyPathsAndSpans()
    {
        var first = Location.Create("A.cs", new TextSpan(5, 1), new LinePositionSpan());
        var second = Location.Create("B.cs", new TextSpan(2, 1), new LinePositionSpan());

        await Assert.That(_comparer.Compare(first, second)).IsGreaterThan(0);
    }

    [Test]
    public async Task Compare_DifferentPathsAndSpans_OrdersByPath()
    {
        var first = ParseLocation("class A { }", "A.cs");
        var second = ParseLocation("class B { }", "B.cs");

        await Assert.That(_comparer.Compare(first, second)).IsLessThan(0);
        await Assert.That(_comparer.Compare(second, first)).IsGreaterThan(0);
        await Assert.That(_comparer.Compare(first, first)).IsEqualTo(0);
    }

    [Test]
    public async Task Compare_SamePathDifferentSpans_OrdersBySpan()
    {
        var tree = CSharpSyntaxTree.ParseText("class A { int x; int y; }", path: "A.cs");
        var nodes = tree.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.VariableDeclaratorSyntax>().ToArray();

        await Assert.That(_comparer.Compare(nodes[0].GetLocation(), nodes[1].GetLocation())).IsLessThan(0);
    }

    private static Location ParseLocation(string source, string path)
    {
        return CSharpSyntaxTree.ParseText(source, path: path)
            .GetRoot()
            .DescendantNodes()
            .First()
            .GetLocation();
    }
}

