// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Objects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoseLynn.Analyzers;

namespace Fixalis.Analyzers;

#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MethodShouldAcceptCancellationTokenAnalyzer
    : FixalisDiagnosticAnalyzer
{
    private const string CancellationTokenMetadataName = "System.Threading.CancellationToken";

    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);

        context.RegisterSyntaxNodeAction(
            AnalyzeMethodDeclaration,
            SyntaxKind.MethodDeclaration);
        context.RegisterSyntaxNodeAction(
            AnalyzeLocalFunction,
            SyntaxKind.LocalFunctionStatement);
    }

    private void AnalyzeMethodDeclaration(SyntaxNodeAnalysisContext context)
    {
        var declaration = (MethodDeclarationSyntax)context.Node;
        var method = context.SemanticModel.GetDeclaredSymbol(
            declaration,
            context.CancellationToken)!;

        AnalyzeMethod(
            context,
            method,
            (SyntaxNode?)declaration.Body ?? declaration.ExpressionBody?.Expression);
    }

    private void AnalyzeLocalFunction(SyntaxNodeAnalysisContext context)
    {
        var declaration = (LocalFunctionStatementSyntax)context.Node;
        var method = context.SemanticModel.GetDeclaredSymbol(
            declaration,
            context.CancellationToken)!;

        AnalyzeMethod(
            context,
            method,
            (SyntaxNode?)declaration.Body ?? declaration.ExpressionBody?.Expression);
    }

    private void AnalyzeMethod(
        SyntaxNodeAnalysisContext context,
        IMethodSymbol method,
        SyntaxNode? body)
    {
        if (method.IsOverride || IsInterfaceImplementation(method))
        {
            return;
        }

        if (method.Parameters.Any(p =>
            p.Type.ToDisplayString() == CancellationTokenMetadataName))
        {
            return;
        }

        if (!IsTaskLikeReturnType(method.ReturnType))
        {
            return;
        }

        // Interface and abstract declarations carry the intention in the
        // signature; there is no body to inspect.
        if (method.IsAbstract || method.ContainingType.TypeKind == TypeKind.Interface)
        {
            Report(context, method);
            return;
        }

        if (body is not null
            && HasCancelableInvocation(context.SemanticModel, body, context.CancellationToken))
        {
            Report(context, method);
        }
    }

    private static void Report(SyntaxNodeAnalysisContext context, IMethodSymbol method)
    {
        var location = method.Locations.FirstOrDefault();
        if (location is not null)
        {
            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0043(location));
        }
    }

    private static bool HasCancelableInvocation(
        SemanticModel semanticModel,
        SyntaxNode body,
        CancellationToken cancellationToken)
    {
        var operation = semanticModel.GetOperation(body, cancellationToken)!;

        foreach (var descendant in operation.Descendants().Prepend(operation))
        {
            if (descendant is IInvocationOperation invocation
                && IsCancelable(invocation.TargetMethod))
            {
                return true;
            }

            if (descendant is IObjectCreationOperation creation
                && creation.Constructor?.Parameters.Any(IsCancellationTokenType) is true)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsCancelable(IMethodSymbol method)
    {
        if (method.Parameters.Any(IsCancellationTokenType))
        {
            return true;
        }

        if (method.ContainingType.ToDisplayString() == "System.Threading.Tasks.Task"
            && method.Name is "Delay" or "WhenAll" or "WhenAny")
        {
            return true;
        }

        // A call can select an overload without a token while the API family
        // still accepts one, such as Task.Run or Task.Delay.
        return method.ContainingType.GetMembers(method.Name)
            .OfType<IMethodSymbol>()
            .Any(candidate => candidate.Parameters.Any(IsCancellationTokenType));
    }

    private static bool IsCancellationTokenType(IParameterSymbol parameter)
    {
        return parameter.Type.ToDisplayString() == CancellationTokenMetadataName;
    }

    private static bool IsTaskLikeReturnType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType)
        {
            return false;
        }

        var definition = namedType.OriginalDefinition;
        return definition.Name is "Task" or "ValueTask"
            && definition.ContainingNamespace.ToDisplayString()
                == "System.Threading.Tasks";
    }

    private static bool IsInterfaceImplementation(IMethodSymbol method)
    {
        if (method.ExplicitInterfaceImplementations.Length > 0)
        {
            return true;
        }

        var containingType = method.ContainingType;
        if (containingType.TypeKind == TypeKind.Interface)
        {
            return false;
        }

        foreach (var interfaceType in containingType.AllInterfaces)
        {
            foreach (var interfaceMethod in interfaceType.GetMembers(method.Name).OfType<IMethodSymbol>())
            {
                var implementation = containingType.FindImplementationForInterfaceMember(interfaceMethod);
                if (SymbolEqualityComparer.Default.Equals(implementation, method))
                {
                    return true;
                }
            }
        }

        return false;
    }
}

