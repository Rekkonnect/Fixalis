// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Dentextist;

namespace Fixalis.InternalGenerators;

// Copied from Dentextist due to the sealed constraint
public class CSharpCodeBuilder : IndentedStringBuilder
{
    public CSharpCodeBuilder(char indentationCharacter, int indentationSize)
        : base(indentationCharacter, indentationSize)
    {
    }

    public BracketBlock EnterBracketBlock(char open = '{', char close = '}')
    {
        return new BracketBlock(this, open, close);
    }

    public readonly struct BracketBlock : IDisposable
    {
        private readonly CSharpCodeBuilder _builder;

        private readonly char _close;

        [Obsolete("Do not use the parameterless constructor", true)]
        public BracketBlock()
        {
            _builder = null!;
        }

        public BracketBlock(CSharpCodeBuilder builder, char open, char close)
        {
            _builder = builder;
            _close = close;
            _builder.AppendLine(open);
            _builder.NestingLevel++;
        }

        public void Dispose()
        {
            _builder.NestingLevel--;
            _builder.AppendLine(_close);
        }
    }
}

