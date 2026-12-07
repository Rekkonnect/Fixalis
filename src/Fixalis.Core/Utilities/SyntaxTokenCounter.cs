// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public sealed class SyntaxTokenCounter : SyntaxWalker
{
    private long _counter = 0;

    public long CountedTokens => _counter;

    private SyntaxTokenCounter()
        : base(SyntaxWalkerDepth.StructuredTrivia)
    {
    }

    protected override void VisitToken(SyntaxToken token)
    {
        _counter++;
        base.VisitToken(token);
    }

    public static long CountTokens(SyntaxNode compilationUnit)
    {
        var counter = new SyntaxTokenCounter();
        counter.Visit(compilationUnit);
        return counter.CountedTokens;
    }
}

