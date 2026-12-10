// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fixalis.Core.Utilities;

[ImportedRoseLynnUtility]
public static class MethodSymbolExtensions
{
    extension(IMethodSymbol method)
    {
        public bool IsPrimaryConstructor(
            CancellationToken cancellationToken)
        {
            if (method.DeclaringSyntaxReferences is [var firstReference, ..])
            {
                var syntax = firstReference.GetSyntax(cancellationToken);
                if (syntax is BaseTypeDeclarationSyntax)
                {
                    return true;
                }
            }

            return false;
        }

        public async Task<bool> IsPrimaryConstructorAsync(
            CancellationToken cancellationToken)
        {
            if (method.DeclaringSyntaxReferences is [var firstReference, ..])
            {
                var syntax = await firstReference.GetSyntaxAsync(cancellationToken);
                if (syntax is BaseTypeDeclarationSyntax)
                {
                    return true;
                }
            }

            return false;
        }

        public IParameterSymbol? GetExtensionMethodParameter()
        {
            if (method.MethodKind is MethodKind.ReducedExtension)
            {
                return GetExtensionMethodParameter(method.OriginalDefinition);
            }

            if (method.IsExtensionMethod)
            {
                return method.Parameters.FirstOrDefault();
            }

            return null;
        }

        public ITypeSymbol? GetActualReceiverType()
        {
            var extensionParameter = method.GetExtensionMethodParameter();
            if (extensionParameter is not null)
            {
                return extensionParameter.Type;
            }

            if (method.IsStatic)
            {
                return null;
            }

            return method.ReceiverType;
        }

        public bool ImplementsInterface(
            INamedTypeSymbol? @interface)
        {
            if (method.ExplicitInterfaceImplementations
                .Any(s => s.ContainingType.Equals(@interface, SymbolEqualityComparer.Default)))
            {
                return true;
            }

            foreach (var interfaceMethod in @interface?.GetMembers().OfType<IMethodSymbol>() ?? [])
            {
                if (method.Equals(
                        method.ContainingType.FindImplementationForInterfaceMember(interfaceMethod),
                        SymbolEqualityComparer.Default))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsParameterless()
        {
            return method.Parameters.Length is 0;
        }

        public bool IsParameterlessAndNonGeneric()
        {
            return method.IsParameterless()
                && !method.IsGenericMethod;
        }
    }
}

