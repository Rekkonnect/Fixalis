// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public static class CommonSyntaxAnnotations
{
    public static SyntaxAnnotation CreateDummyAnnotation()
    {
        const string annotationName = "Common.Dummy";
        var value = DateTime.Now.Ticks.ToString();
        return new(annotationName, value);
    }
}

