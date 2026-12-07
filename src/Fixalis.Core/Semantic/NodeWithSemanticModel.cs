// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Core.Semantic;

[ImportedRoseLynnUtility]
public readonly record struct NodeWithSemanticModel(SyntaxNode? Node, SemanticModel? Model);

