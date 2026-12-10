// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoseLynn.CSharp.Syntax;

namespace Fixalis.Tests.Utilities;

[ImportedRoseLynnUtility]
public static class GlobalSyntaxFeaturesHelpers
{
    public static GlobalSyntaxFeatures GetGlobalSyntaxFeatures(this SyntaxNode node)
    {
        var features = GlobalSyntaxFeatures.None;

        if (node is CompilationUnitSyntax compilationUnit)
        {
            if (compilationUnit.Usings
                .Any(s => s.GlobalKeyword != default))
            {
                features |= GlobalSyntaxFeatures.GlobalUsings;
            }

            if (compilationUnit.AttributeLists
                .Any(s => s.HasTarget(AttributeListTarget.Assembly)))
            {
                features |= GlobalSyntaxFeatures.AssemblyAttributes;
            }

            if (compilationUnit.AttributeLists
                .Any(s => s.HasTarget(AttributeListTarget.Module)))
            {
                features |= GlobalSyntaxFeatures.ModuleAttributes;
            }

            if (compilationUnit.Members.FirstOrDefault() is GlobalStatementSyntax)
            {
                features |= GlobalSyntaxFeatures.FileProgram;
            }
        }

        return features;
    }
}

