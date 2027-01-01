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
/// Reports the last link of a parameter chain: a parameter that is read exactly
/// once, only to pass its value into a parameter the callee never reads.
/// </summary>
/// <remarks>
/// <para>
/// A plain build reports nothing for an unused parameter, and the toolchain
/// reports a parameter only where the parameter itself is never read. The
/// parameter this rule reports is read, so no toolchain diagnostic occupies the
/// same span; <c>docs/rules/FXL0096.md</c> records the probe and the test that
/// asserts it.
/// </para>
/// <para>
/// The receiving parameter is out of scope when it cannot lose its signature:
/// overrides, virtual and abstract members, interface implementations, extension
/// methods, generic methods, <c>params</c> and the <c>ref</c> family. No edit can
/// remove a parameter above such a member, so the chain is not reported. A
/// forwarding parameter is still reported when it is itself an override, because
/// the receiving parameter remains removable and the code fix stops at the
/// override instead of touching its signature.
/// </para>
/// </remarks>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class UnusedParameterChainAnalyzer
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

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var declaration = (MethodDeclarationSyntax)context.Node;
        var body = GetBody(declaration);
        if (body is null)
        {
            return;
        }

        var semanticModel = context.SemanticModel;
        var method = semanticModel.GetDeclaredSymbol(
            declaration,
            context.CancellationToken) as IMethodSymbol;

        if (method is null || method.DeclaringSyntaxReferences.Length is not 1)
        {
            return;
        }

        foreach (var parameter in method.Parameters)
        {
            var argument = FindSingleForwardingArgument(
                body,
                parameter,
                semanticModel,
                context.CancellationToken);

            if (argument is null)
            {
                continue;
            }

            var receivingParameter = FindReceivingParameter(
                argument,
                semanticModel,
                context.CancellationToken);

            if (receivingParameter is null
                || !CanRemoveParameter(receivingParameter)
                || IsMentioned(receivingParameter, context.CancellationToken))
            {
                continue;
            }

            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0096(
                    GetParameterLocation(parameter, context.CancellationToken),
                    parameter.Name,
                    receivingParameter.Name));
        }
    }

    private static ArgumentSyntax? FindSingleForwardingArgument(
        SyntaxNode body,
        IParameterSymbol parameter,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        ArgumentSyntax? forwardingArgument = null;

        foreach (var identifier in body.DescendantNodesAndSelf()
            .OfType<IdentifierNameSyntax>())
        {
            if (identifier.Identifier.ValueText != parameter.Name)
            {
                continue;
            }

            if (!SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol,
                parameter))
            {
                continue;
            }

            // A read that is anything other than the whole expression of one
            // argument means the parameter is used for its value, so it is not a
            // link in a chain. Two argument reads are ambiguous and are skipped.
            if (identifier.Parent is not ArgumentSyntax argument
                || argument.Expression != identifier
                || !argument.RefKindKeyword.IsKind(SyntaxKind.None)
                || forwardingArgument is not null)
            {
                return null;
            }

            forwardingArgument = argument;
        }

        return forwardingArgument;
    }

    private static IParameterSymbol? FindReceivingParameter(
        ArgumentSyntax argument,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (argument.Parent is not ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation })
        {
            return null;
        }

        if (semanticModel.GetOperation(invocation, cancellationToken)
            is not IInvocationOperation operation)
        {
            // A constructor initializer, an indexer access or <c>nameof</c> has no
            // invocable method this rule can reason about.
            return null;
        }

        foreach (var argumentOperation in operation.Arguments)
        {
            if (argumentOperation.Syntax == argument)
            {
                return argumentOperation.Parameter;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether the parameter can lose its declaration without breaking a
    /// signature contract. The same predicate gates the chain reach in the code
    /// fix; the two are kept separate so the analyzer never references the Pro
    /// assembly.
    /// </summary>
    private static bool CanRemoveParameter(IParameterSymbol parameter)
    {
        if (parameter.IsParams || parameter.RefKind is not RefKind.None)
        {
            return false;
        }

        if (parameter.ContainingSymbol is not IMethodSymbol method)
        {
            return false;
        }

        if (method.MethodKind is not MethodKind.Ordinary
            || method.IsExtensionMethod
            || method.Arity is not 0
            || method.DeclaringSyntaxReferences.Length is not 1)
        {
            return false;
        }

        if (method.IsOverride
            || method.IsVirtual
            || method.IsAbstract
            || method.ExplicitInterfaceImplementations.Length is not 0
            || method.ContainingType is null
            || method.ContainingType.TypeKind is TypeKind.Interface)
        {
            return false;
        }

        return !ImplementsInterfaceMember(method);
    }

    private static bool ImplementsInterfaceMember(IMethodSymbol method)
    {
        var containingType = method.ContainingType;
        if (containingType is null)
        {
            return false;
        }

        foreach (var interfaceType in containingType.AllInterfaces)
        {
            foreach (var interfaceMember in interfaceType.GetMembers())
            {
                if (interfaceMember is not IMethodSymbol interfaceMethod)
                {
                    continue;
                }

                var implementation = containingType.FindImplementationForInterfaceMember(interfaceMethod);
                if (implementation is not null
                    && SymbolEqualityComparer.Default.Equals(implementation, method))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the declaration body of the parameter spells its name. This is a
    /// syntactic check on purpose: when the body never spells the name the
    /// parameter is certainly unread, and when the name is spelled but binds to
    /// another symbol the parameter is treated as read, which only suppresses a
    /// report. It also avoids asking for a semantic model of a tree other than
    /// the one being analyzed.
    /// </summary>
    private static bool IsMentioned(
        IParameterSymbol parameter,
        CancellationToken cancellationToken)
    {
        if (parameter.ContainingSymbol is not IMethodSymbol method
            || method.DeclaringSyntaxReferences.Length is not 1)
        {
            return true;
        }

        var declaration = method.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken);
        var body = GetBody(declaration);
        if (body is null)
        {
            return true;
        }

        return body.DescendantNodesAndSelf()
            .OfType<IdentifierNameSyntax>()
            .Any(identifier => identifier.Identifier.ValueText == parameter.Name);
    }

    private static Location GetParameterLocation(
        IParameterSymbol parameter,
        CancellationToken cancellationToken)
    {
        var parameterSyntax = parameter.DeclaringSyntaxReferences
            .FirstOrDefault()?
            .GetSyntax(cancellationToken) as ParameterSyntax;

        return parameterSyntax?.Identifier.GetLocation()
            ?? parameter.Locations.FirstOrDefault()
            ?? Location.None;
    }

    private static SyntaxNode? GetBody(SyntaxNode declaration)
    {
        return declaration switch
        {
            MethodDeclarationSyntax method => (SyntaxNode?)method.Body
                ?? method.ExpressionBody,
            _ => null,
        };
    }
}

