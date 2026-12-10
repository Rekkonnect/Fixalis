// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class LockOnWeakIdentityAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterOperationAction(
            AnalyzeLock,
            OperationKind.Lock);
    }

    private void AnalyzeLock(OperationAnalysisContext context)
    {
        var lockOperation = (ILockOperation)context.Operation;
        var lockedValue = lockOperation.LockedValue;
        if (!HasWeakIdentity(lockedValue))
        {
            return;
        }

        var location = lockedValue.Syntax.GetLocation();
        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0057(location));
    }

    private static bool HasWeakIdentity(IOperation operation)
    {
        return operation switch
        {
            IInstanceReferenceOperation
            {
                ReferenceKind: InstanceReferenceKind.ContainingTypeInstance,
            } => true,
            ITypeOfOperation => true,
            ILiteralOperation literal => IsStringLiteral(literal),
            IFieldReferenceOperation field => IsExternallyVisible(field.Field),
            IPropertyReferenceOperation property => IsExternallyVisible(property.Property),
            _ => false,
        };
    }

    private static bool IsStringLiteral(ILiteralOperation literal)
    {
        return literal.ConstantValue is
        {
            HasValue: true,
            Value: string,
        };
    }

    private static bool IsExternallyVisible(ISymbol symbol)
    {
        return symbol.DeclaredAccessibility is
            Accessibility.Public
            or Accessibility.Protected
            or Accessibility.ProtectedOrInternal;
    }
}

