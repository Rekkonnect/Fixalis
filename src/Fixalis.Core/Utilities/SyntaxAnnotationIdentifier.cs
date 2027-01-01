// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using System.Composition;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public readonly record struct SyntaxAnnotationIdentifier(string Kind, string Data)
{
    public bool Matches(SyntaxAnnotation annotation)
    {
        return annotation.Kind == Kind
            && annotation.Data == Data
            ;
    }
}

