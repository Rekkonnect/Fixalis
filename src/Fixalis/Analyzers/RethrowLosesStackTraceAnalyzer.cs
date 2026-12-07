// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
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
public sealed class RethrowLosesStackTraceAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeThrow,
            OperationKind.Throw);
    }

    private void AnalyzeThrow(OperationAnalysisContext context)
    {
        var throwOperation = (IThrowOperation)context.Operation;

        // `throw;` has no expression; only `throw exception;` is a rethrow that
        // resets the stack trace.
        var expression = throwOperation.Exception;
        if (expression is null)
        {
            return;
        }

        // Only a rethrow of the caught exception variable is a stack-trace-
        // losing rethrow. `throw new ...` inside a catch is a new exception.
        if (!IsCaughtExceptionReference(expression, throwOperation))
        {
            return;
        }

        var location = throwOperation.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0055(location));
    }

    private static bool IsCaughtExceptionReference(IOperation operation, IThrowOperation throwOperation)
    {
        while (operation is IConversionOperation conversion && conversion.IsImplicit)
        {
            operation = conversion.Operand;
        }

        var referencedName = operation switch
        {
            ILocalReferenceOperation local => local.Local.Name,
            IParameterReferenceOperation parameter => parameter.Parameter.Name,
            _ => null,
        };

        if (referencedName is null)
        {
            return false;
        }

        var catchClause = throwOperation.Syntax.Ancestors()
            .OfType<CatchClauseSyntax>()
            .FirstOrDefault();

        return catchClause?.Declaration?.Identifier.ValueText == referencedName;
    }
}

