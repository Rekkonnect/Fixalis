// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.InternalGenerators.Core;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Fixalis.Analyzers;

[CommonTypeUnion(
    unionTypes: [
        typeof(CodeBlockAnalysisContext),
        typeof(AdditionalFileAnalysisContext),
        typeof(CompilationAnalysisContext),
        typeof(OperationAnalysisContext),
        typeof(OperationBlockAnalysisContext),
        typeof(SyntaxNodeAnalysisContext),
        typeof(SyntaxTreeAnalysisContext),
        typeof(SymbolAnalysisContext),
    ],
    filters: CommonTypeUnionMembersFilters.PartiallyCommon)]
public sealed partial class AnalysisContextUnion
{
}

