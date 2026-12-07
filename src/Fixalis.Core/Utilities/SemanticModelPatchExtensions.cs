// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Core.Utilities;

public static class SemanticModelPatchExtensions
{
    // This behavior does not seem like a true bug; we should consider evaluating whether Roslyn has
    // indeed pathched this in later versions, or if we are using this behavior for non-nullable
    // context cases, and the special-casing is intended as an exercise for the reader.
    [RoslynPatchExtension("4.14.0")]
    public static MutableTypeInfo GetTypeInfoPatched(
        this SemanticModel model,
        SyntaxNode syntax,
        CancellationToken cancellationToken = default)
    {
        MutableTypeInfo typeInfo = model.GetTypeInfo(syntax, cancellationToken);
        if (typeInfo.Type is { IsValueType: false, NullableAnnotation: NullableAnnotation.None })
        {
            if (syntax is NullableTypeSyntax)
            {
                // Disregard the nullable annotation context
                typeInfo.SetTypeNullability(NullableAnnotation.Annotated);
            }
        }

        return typeInfo;
    }
}

