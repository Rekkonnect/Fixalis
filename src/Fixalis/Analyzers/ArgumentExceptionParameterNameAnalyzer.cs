// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ArgumentExceptionParameterNameAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private static readonly string[] ArgumentExceptionMetadataNames =
    [
        "System.ArgumentException",
        "System.ArgumentNullException",
        "System.ArgumentOutOfRangeException",
    ];

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeObjectCreation,
            OperationKind.ObjectCreation);
    }

    private void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        var objectCreation = (IObjectCreationOperation)context.Operation;
        var constructor = objectCreation.Constructor;

        if (constructor is null ||
            !ArgumentExceptionMetadataNames.Contains(
                constructor.ContainingType?.ToDisplayString(),
                StringComparer.Ordinal))
        {
            return;
        }

        var paramNameParameter = FindParameterNameParameter(constructor);
        if (paramNameParameter is null)
        {
            // The constructor has no paramName parameter at all (e.g. the
            // single-argument message-only constructor). Mark the constructor
            // type name, the source that lacks the parameter.
            Report(context, GetConstructorTypeLocation(objectCreation));
            return;
        }

        var paramNameArgument = objectCreation.Arguments.FirstOrDefault(
            argument => argument.Parameter?.Name == paramNameParameter.Name);

        if (paramNameArgument is null)
        {
            Report(context, objectCreation.Syntax.GetLocation());
            return;
        }

        if (!IsParameterNameExpression(paramNameArgument.Value))
        {
            Report(context, paramNameArgument.Syntax.GetLocation());
        }
    }

    private static Location GetConstructorTypeLocation(IObjectCreationOperation objectCreation)
    {
        if (objectCreation.Syntax is ObjectCreationExpressionSyntax objectCreationSyntax)
        {
            return objectCreationSyntax.Type.GetLocation();
        }

        return objectCreation.Syntax.GetLocation();
    }

    private static IParameterSymbol? FindParameterNameParameter(IMethodSymbol constructor)
    {
        foreach (var parameter in constructor.Parameters)
        {
            if (parameter.Name is "paramName" or "paramNameExpression" &&
                parameter.Type.SpecialType == SpecialType.System_String)
            {
                return parameter;
            }
        }

        return null;
    }

    private static bool IsParameterNameExpression(IOperation operation)
    {
        return operation switch
        {
            // nameof(parameter)
            INameOfOperation nameOf
                => nameOf.Argument is IParameterReferenceOperation,

            // A direct parameter reference.
            _ => operation is IParameterReferenceOperation,
        };
    }

    private void Report(OperationAnalysisContext context, Location location)
    {
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0053(location));
    }
}

