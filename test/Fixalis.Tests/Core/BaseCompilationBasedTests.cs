// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities;
using Fixalis.Tests.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Diagnostics.CodeAnalysis;

namespace Fixalis.Tests.Core;

public abstract class BaseCompilationBasedTests
{
    public static Compilation CreateCSharpCompilation(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string code,
        CancellationToken cancellationToken,
        out SyntaxTree tree)
    {
        tree = CSharpSyntaxTree.ParseText(
            code,
            options: CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview),
            cancellationToken: cancellationToken);
        return CreateCSharpCompilation(tree);
    }

    public static Compilation CreateCSharpCompilation(SyntaxTree tree)
    {
        return CSharpCompilation
            .Create(
                assemblyName: null,
                syntaxTrees: [tree])
            .WithReferences(CompilationReferences.Runnable)
            ;
    }

    public static async Task<TSyntax?> FindFirstSyntaxWithText<TSyntax>(
        [StringSyntax(PredefinedEmbeddedLanguageNames.CSharpTest)]
        string code,
        string soughtSubstring,
        CancellationToken cancellationToken)
        where TSyntax : SyntaxNode
    {
        var compilation = CreateCSharpCompilation(
            code,
            cancellationToken,
            out var tree);

        return await tree.FindFirstSyntaxWithText<TSyntax>(
            soughtSubstring, cancellationToken);
    }
}

