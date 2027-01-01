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
/// Reports a primary constructor parameter that an instance member reads
/// directly. The parameter is a capture: the member reads the constructor
/// argument every time it runs, and the type never stores it in a field or
/// property of its own. The rule asks for that explicit storage.
/// </summary>
/// <remarks>
/// The analysis binds every identifier with the semantic model, so a method
/// parameter or local that shadows the constructor parameter is not reported.
/// Records are out of scope: a positional record parameter already defines a
/// property. `nameof` and initializer reads are out of scope too, because they
/// either do not read the value or already store it.
/// </remarks>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class PrimaryConstructorCaptureAnalyzer
    : FixalisDiagnosticAnalyzer
{
    protected sealed override DiagnosticDescriptorStorageBase DiagnosticDescriptorStorage
        => Singleton<FxlDiagnosticDescriptorStorage>.Instance;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(
            AnalyzeType,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration);
    }

    private void AnalyzeType(SyntaxNodeAnalysisContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        if (declaration.ParameterList is null)
        {
            return;
        }

        var semanticModel = context.SemanticModel;
        var cancellationToken = context.CancellationToken;

        foreach (var parameterSyntax in declaration.ParameterList.Parameters)
        {
            if (semanticModel.GetDeclaredSymbol(parameterSyntax, cancellationToken)
                is not IParameterSymbol parameter)
            {
                continue;
            }

            var firstRead = FindCapturedReads(
                    declaration, parameter, semanticModel, cancellationToken)
                .FirstOrDefault();

            if (firstRead is null)
            {
                continue;
            }

            ReportDiagnostic(context,
                DiagnosticsFactory.CreateFXL0097(
                    firstRead.GetLocation(),
                    parameter.Name));
        }
    }

    /// <summary>
    /// Every identifier inside an instance member body that reads the
    /// constructor parameter. Shared with the code fix, which rewrites the same
    /// nodes.
    /// </summary>
    internal static IEnumerable<IdentifierNameSyntax> FindCapturedReads(
        TypeDeclarationSyntax declaration,
        IParameterSymbol parameter,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var member in declaration.Members)
        {
            if (member is not MethodDeclarationSyntax
                and not PropertyDeclarationSyntax
                and not IndexerDeclarationSyntax)
            {
                continue;
            }

            foreach (var identifier in member.DescendantNodes()
                .OfType<IdentifierNameSyntax>())
            {
                if (identifier.Identifier.ValueText != parameter.Name)
                {
                    continue;
                }

                if (!IsMemberRead(identifier))
                {
                    continue;
                }

                if (!SymbolEqualityComparer.Default.Equals(
                    semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol,
                    parameter))
                {
                    continue;
                }

                yield return identifier;
            }
        }
    }

    private static bool IsMemberRead(IdentifierNameSyntax identifier)
    {
        if (identifier.FirstAncestorOrSelf<AttributeSyntax>() is not null
            || identifier.FirstAncestorOrSelf<ConstructorInitializerSyntax>() is not null)
        {
            return false;
        }

        // A field or property initializer already stores the value.
        if (identifier.FirstAncestorOrSelf<EqualsValueClauseSyntax>() is
            { Parent: VariableDeclaratorSyntax or PropertyDeclarationSyntax })
        {
            return false;
        }

        return !IsNameOf(identifier);
    }

    internal static bool IsNameOf(IdentifierNameSyntax identifier)
    {
        return identifier.Parent is ArgumentSyntax
        {
            Parent: ArgumentListSyntax
            {
                Parent: InvocationExpressionSyntax invocation
            }
        }
            && invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" };
    }
}

