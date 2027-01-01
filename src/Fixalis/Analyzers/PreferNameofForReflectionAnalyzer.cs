// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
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
public sealed class PreferNameofForReflectionAnalyzer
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

        if (!IsGetMethodWithName(method))
        {
            return;
        }

        if (invocation.Arguments.Length < 1)
        {
            return;
        }

        var nameArgument = invocation.Arguments[0];
        if (nameArgument.Value is INameOfOperation)
        {
            return;
        }

        if (!nameArgument.Value.ConstantValue.HasValue)
        {
            return;
        }

        var constantValue = nameArgument.Value.ConstantValue.Value;
        if (constantValue is not string memberName)
        {
            return;
        }

        if (string.IsNullOrEmpty(memberName))
        {
            return;
        }

        if (invocation.Arguments.Length >= 2)
        {
            var bindingFlagsArgument = invocation.Arguments[1];
            if (bindingFlagsArgument.Value.ConstantValue.HasValue)
            {
                var bindingFlagsValue = bindingFlagsArgument.Value.ConstantValue.Value;
                if (bindingFlagsValue is int intValue)
                {
                    var bindingFlags = (BindingFlags)intValue;
                    if (!bindingFlags.HasFlag(BindingFlags.Public))
                    {
                        return;
                    }
                }
            }
        }

        var location = nameArgument.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0031(location));
    }

    private static bool IsGetMethodWithName(IMethodSymbol method)
    {
        if (method.Name is not ("GetMethod" or "GetProperty" or "GetField" or "GetEvent"))
        {
            return false;
        }

        var containingType = method.ContainingType;
        return containingType.Name is "Type" &&
               containingType.ContainingNamespace.HasQualifiedName("System");
    }
}

