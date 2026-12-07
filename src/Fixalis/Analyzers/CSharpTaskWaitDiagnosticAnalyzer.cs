// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace Fixalis.Analyzers;

public abstract class CSharpTaskWaitDiagnosticAnalyzer : FixalisDiagnosticAnalyzer
{
    protected static bool IsTaskWait(IMethodSymbol targetMethod)
    {
        // global::System.Threading.Tasks.Task
        return targetMethod.Name is nameof(Task.Wait)
            && targetMethod.ContainingType is { Name: nameof(Task) } and var taskType
            && taskType.ContainingNamespace.HasQualifiedName("System.Threading.Tasks")
            ;
    }
}

