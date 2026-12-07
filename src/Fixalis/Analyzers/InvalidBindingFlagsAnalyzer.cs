// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;
using System.Reflection;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class InvalidBindingFlagsAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeInvocation,
            OperationKind.Invocation);
    }

    private void AnalyzeInvocation(OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (method is null)
        {
            return;
        }

        if (!IsGetMemberMethod(method))
        {
            return;
        }

        var hasBindingFlagsArgument = false;
        foreach (var argument in invocation.Arguments)
        {
            var parameter = argument.Parameter;
            if (parameter is null)
            {
                continue;
            }

            if (parameter.Type.ToDisplayString() != "System.Reflection.BindingFlags")
            {
                continue;
            }

            hasBindingFlagsArgument = true;
            if (!argument.Value.ConstantValue.HasValue)
            {
                continue;
            }

            var constantValue = argument.Value.ConstantValue.Value;
            var bindingFlags = (BindingFlags)(int)constantValue!;

            if (IsInvalidBindingFlagsCombination(bindingFlags))
            {
                var location = invocation.Syntax.GetLocation();
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0030(location));
            }
        }
        if (!hasBindingFlagsArgument)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0030(invocation.Syntax.GetLocation()));
        }
    }
    private static bool IsGetMemberMethod(IMethodSymbol method)
    {
        if (method.Name is not ("GetMethod" or "GetProperty" or "GetField" or "GetEvent" or "GetMember"))
        {
            return false;
        }

        var containingType = method.ContainingType;
        return containingType.Name is "Type" &&
               containingType.ContainingNamespace.HasQualifiedName("System");
    }

    private static bool IsInvalidBindingFlagsCombination(BindingFlags bindingFlags)
    {
        var hasPublic = bindingFlags.HasFlag(BindingFlags.Public);
        var hasNonPublic = bindingFlags.HasFlag(BindingFlags.NonPublic);
        var hasStatic = bindingFlags.HasFlag(BindingFlags.Static);
        var hasInstance = bindingFlags.HasFlag(BindingFlags.Instance);

        if (!hasPublic && !hasNonPublic)
        {
            return true;
        }

        if (!hasStatic && !hasInstance)
        {
            return true;
        }

        return false;
    }
}

