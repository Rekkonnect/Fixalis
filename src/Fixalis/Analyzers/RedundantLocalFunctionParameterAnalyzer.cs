// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

/// <summary>
/// Reports a parameter of a local function that receives the same enclosing
/// parameter or field at every call site. The parameter adds nothing: the local
/// function can read the value directly, which removes an argument from every
/// call.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class RedundantLocalFunctionParameterAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeMethod,
            SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        if (method.Body is null)
        {
            return;
        }

        SemanticModel semanticModel = context.SemanticModel;
        CancellationToken cancellationToken = context.CancellationToken;
        if (semanticModel.GetDeclaredSymbol(method, cancellationToken) is not { } methodSymbol)
        {
            return;
        }

        foreach (var localFunction in LocalFunctionSymbols.GetLocalFunctions(method))
        {
            // A static local function cannot capture, so the parameter has to stay.
            if (localFunction.Modifiers.Any(SyntaxKind.StaticKeyword))
            {
                continue;
            }

            if (semanticModel.GetDeclaredSymbol(localFunction, cancellationToken)
                is not IMethodSymbol localSymbol)
            {
                continue;
            }

            var references = LocalFunctionSymbols.FindReferences(
                method,
                localFunction,
                semanticModel,
                cancellationToken);
            if (references.Count is 0)
            {
                continue;
            }

            var callSites = new List<InvocationExpressionSyntax>(references.Count);
            foreach (var reference in references)
            {
                // A method group conversion cannot drop an argument, so any
                // reference that is not a direct call makes the whole rule silent.
                if (reference.Parent is not InvocationExpressionSyntax call
                    || call.Expression != reference)
                {
                    callSites.Clear();
                    break;
                }

                callSites.Add(call);
            }

            if (callSites.Count is 0)
            {
                continue;
            }

            for (int index = 0; index < localSymbol.Parameters.Length; index++)
            {
                var parameterSyntax = localFunction.ParameterList.Parameters[index];
                var parameter = localSymbol.Parameters[index];

                if (LocalFunctionSymbols.DeclaresName(
                    localFunction,
                    parameterSyntax,
                    parameter.Name))
                {
                    continue;
                }

                ISymbol? captured = null;
                bool uniform = true;

                foreach (var call in callSites)
                {
                    var arguments = call.ArgumentList.Arguments;
                    if (arguments.Count != localSymbol.Parameters.Length)
                    {
                        uniform = false;
                        break;
                    }

                    var argument = arguments[index];
                    if (argument.NameColon is not null
                        || argument.Expression is not IdentifierNameSyntax identifier
                        || argument.RefKindKeyword.IsKind(SyntaxKind.None) is false)
                    {
                        uniform = false;
                        break;
                    }

                    if (semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol
                        is not { } argumentSymbol
                        || !IsCapturable(argumentSymbol, methodSymbol))
                    {
                        uniform = false;
                        break;
                    }

                    if (captured is null)
                    {
                        captured = argumentSymbol;
                    }
                    else if (!SymbolEqualityComparer.Default.Equals(captured, argumentSymbol))
                    {
                        uniform = false;
                        break;
                    }
                }

                if (!uniform || captured is null)
                {
                    continue;
                }

                SyntaxNode writeScope = captured is IFieldSymbol
                    ? GetTypeDeclaration(methodSymbol.ContainingType, cancellationToken)
                        ?? method
                    : method;

                if (LocalFunctionSymbols.IsWritten(
                    captured,
                    writeScope,
                    semanticModel,
                    cancellationToken))
                {
                    continue;
                }

                ReportDiagnostic(context,
                    DiagnosticsFactory.CreateFXL0101(
                        parameterSyntax.Identifier.GetLocation(),
                        parameter.Name,
                        localFunction.Identifier.ValueText,
                        captured.Name));
            }
        }
    }

    private static SyntaxNode? GetTypeDeclaration(
        INamedTypeSymbol type,
        CancellationToken cancellationToken)
    {
        return type.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax(cancellationToken))
            .FirstOrDefault();
    }

    private static bool IsCapturable(ISymbol symbol, IMethodSymbol method)
    {
        return symbol switch
        {
            IParameterSymbol parameter
                => SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, method),
            IFieldSymbol field
                => !field.IsStatic
                && SymbolEqualityComparer.Default.Equals(field.ContainingType, method.ContainingType),
            _ => false,
        };
    }
}

