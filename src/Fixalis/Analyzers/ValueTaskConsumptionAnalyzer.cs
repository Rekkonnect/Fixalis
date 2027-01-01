// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Applies a deliberately narrow ValueTask contract with a focused rule per
/// concept: <c>FXL0119</c> forbids a field or property (including a record
/// positional property) from storing a ValueTask; <c>FXL0074</c> forbids
/// consuming a local or parameter more than once by a direct await, GetAwaiter
/// or Result; and <c>FXL0120</c> forbids returning a token that was already
/// consumed from the same block. Returning an untouched local or parameter is
/// treated as a pass-through and is allowed.
/// Expression-bodied methods, lambdas, configured awaits, argument passing and
/// path-sensitive branch analysis are outside the rule's scope.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ValueTaskConsumptionAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string TaskNamespace = "System.Threading.Tasks";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSymbolAction(
            AnalyzeStorageSymbol,
            SymbolKind.Field,
            SymbolKind.Property);

        context.RegisterSyntaxNodeAction(
            AnalyzeMethodDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement);
    }

    private void AnalyzeStorageSymbol(SymbolAnalysisContext context)
    {
        // Auto-property backing fields are already represented by the property
        // declaration itself. Synthesized properties (record positional
        // parameters) are real public storage and are still reported.
        if (context.Symbol is IFieldSymbol { IsImplicitlyDeclared: true })
        {
            return;
        }

        ITypeSymbol type = context.Symbol is IFieldSymbol field
            ? field.Type
            : ((IPropertySymbol)context.Symbol).Type;

        if (!IsValueTaskType(type))
        {
            return;
        }

        ReportDiagnostic(context,
            DiagnosticsFactory.CreateFXL0119(context.Symbol.Locations[0]));
    }

    private void AnalyzeMethodDeclaration(SyntaxNodeAnalysisContext context)
    {
        BlockSyntax? body = context.Node is LocalFunctionStatementSyntax localFunction
            ? localFunction.Body
            : ((MethodDeclarationSyntax)context.Node).Body;

        // Expression-bodied members cannot hold the local intermediate that
        // this rule is about. Their pass-through return is intentionally out
        // of scope.
        if (body is null)
        {
            return;
        }

        if (context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken)
            is IMethodSymbol method)
        {
            foreach (IParameterSymbol parameter in method.Parameters)
            {
                if (IsValueTaskType(parameter.Type))
                {
                    AnalyzeValueTaskSymbol(context, body, parameter);
                }
            }

            foreach (VariableDeclaratorSyntax declarator in body.DescendantNodes().OfType<VariableDeclaratorSyntax>())
            {
                ILocalSymbol? local = context.SemanticModel.GetDeclaredSymbol(
                    declarator,
                    context.CancellationToken) as ILocalSymbol;

                // Locals declared inside a nested local function or lambda
                // belong to that nested method and are analyzed when it is
                // visited.
                if (local is not null
                    && SymbolEqualityComparer.Default.Equals(local.ContainingSymbol, method)
                    && IsValueTaskType(local.Type))
                {
                    AnalyzeValueTaskSymbol(context, body, local);
                }
            }
        }
    }

    private void AnalyzeValueTaskSymbol(
        SyntaxNodeAnalysisContext context,
        BlockSyntax body,
        ISymbol symbol)
    {
        bool hasBeenConsumed = false;

        foreach (IdentifierNameSyntax identifier in body.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (identifier.Identifier.ValueText != symbol.Name)
            {
                continue;
            }

            if (!SymbolEqualityComparer.Default.Equals(
                context.SemanticModel.GetSymbolInfo(identifier, context.CancellationToken).Symbol,
                symbol))
            {
                continue;
            }

            IOperation? operation = context.SemanticModel.GetOperation(
                identifier,
                context.CancellationToken);

            bool isConsumption = operation is not null && IsConsumption(operation);

            if (isConsumption)
            {
                // The first consumption is valid. Every later consumption of
                // the same token is a potential second read of the result.
                if (hasBeenConsumed)
                {
                    ReportDiagnostic(context,
                        DiagnosticsFactory.CreateFXL0074(identifier.GetLocation()));
                }

                hasBeenConsumed = true;
                continue;
            }

            // Returning a token that was already consumed hands a used token
            // to the caller. Returning an untouched token is a pass-through
            // and remains allowed.
            if (hasBeenConsumed
                && operation is not null
                && IsReturnedDirectly(identifier, context.Node))
            {
                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0120(identifier.GetLocation()));
            }
        }
    }

    private static bool IsConsumption(IOperation operation)
    {
        IOperation? parent = operation.Parent;

        // An await of the ValueTask itself is the canonical consumption.
        if (parent is IAwaitOperation)
        {
            return true;
        }

        if (parent is IInvocationOperation invocation
            && invocation.TargetMethod.Name is "GetAwaiter"
            && invocation.Instance is { } invocationInstance
            && invocationInstance.Syntax == operation.Syntax)
        {
            return true;
        }

        // Reading ValueTask<T>.Result is a blocking consumption.
        return parent is IPropertyReferenceOperation propertyReference
            && propertyReference.Property.Name is "Result"
            && propertyReference.Instance is { } propertyInstance
            && propertyInstance.Syntax == operation.Syntax;
    }

    private static bool IsReturnedDirectly(IdentifierNameSyntax identifier, SyntaxNode declaration)
    {
        SyntaxNode expression = identifier;

        while (expression.Parent is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized;
        }

        if (expression.Parent is not ReturnStatementSyntax)
        {
            return false;
        }

        SyntaxNode? owner = expression.Ancestors().FirstOrDefault(static ancestor =>
            ancestor is MethodDeclarationSyntax
                or LocalFunctionStatementSyntax
                or AccessorDeclarationSyntax
                or AnonymousFunctionExpressionSyntax);

        return owner == declaration;
    }

    private static bool IsValueTaskType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType ||
            namedType.ContainingNamespace?.ToDisplayString() != TaskNamespace)
        {
            return false;
        }

        return namedType.MetadataName is "ValueTask" or "ValueTask`1";
    }
}

