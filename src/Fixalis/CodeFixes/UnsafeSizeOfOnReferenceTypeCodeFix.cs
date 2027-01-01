// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;
using System.Linq;

namespace Fixalis.CodeFixes;

/// <summary>
/// Rewrites <c>Unsafe.SizeOf&lt;T&gt;()</c> when <c>T</c> is provably a
/// reference type, and offers the two intent options the user could have meant.
/// </summary>
/// <remarks>
/// <para>
/// The call is the size of a managed reference, so the value-equivalent rewrite
/// is <c>IntPtr.Size</c> on every architecture. A user whose intent was the
/// marshalled size can instead take <c>Marshal.SizeOf&lt;T&gt;()</c>: the generic
/// overload compiles for every reference type, but the marshaller rejects a
/// plain reference type with an <c>ArgumentException</c>, and for an attributed
/// class its marshalled size only coincides with the pointer size on 64-bit. The
/// Marshal action is therefore titled as semantic-safety unproven, while the
/// <c>IntPtr.Size</c> action stays value-equivalent. The equivalence table and
/// the observed probe output are recorded in the fix contract,
/// <c>test/contracts/codefixes/Fixalis.CodeFixes.UnsafeSizeOfOnReferenceTypeCodeFix.json</c>.
/// </para>
/// <para>
/// When <c>T</c> is a type parameter without a <c>class</c> constraint the call
/// is report-only: the runtime instantiation decides the value, so neither
/// <c>IntPtr.Size</c> nor <c>Marshal.SizeOf&lt;T&gt;()</c> is equivalent for
/// every instantiation.
/// </para>
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnsafeSizeOfOnReferenceTypeCodeFix))]
public sealed class UnsafeSizeOfOnReferenceTypeCodeFix
    : CodeFixProvider
{
    /// <summary>The managed-reference size intent; value-equivalent to the call.</summary>
    public const string Title = "Replace with IntPtr.Size, the size of a managed reference";

    /// <summary>
    /// The marshalled-size intent; compiles for every reference type, but the
    /// marshaller rejects a plain reference type, so it is not equivalent.
    /// </summary>
    public const string MarshalTitle
        = "Replace with Marshal.SizeOf<T>(), the marshalled size (semantic safety unproven)";

    /// <summary>The equivalence key of the value-equivalent IntPtr.Size action.</summary>
    public const string EquivalenceKey = nameof(UnsafeSizeOfOnReferenceTypeCodeFix);

    /// <summary>The distinct equivalence key of the Marshal.SizeOf action.</summary>
    public const string MarshalEquivalenceKey
        = nameof(UnsafeSizeOfOnReferenceTypeCodeFix) + ".MarshalSizeOf";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ["FXL0041"];

    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken);

        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var invocation = root.FindNode(diagnostic.Location.SourceSpan)
                .FirstAncestorOrSelf<InvocationExpressionSyntax>();

            if (invocation is null
                || !IsReferenceTypeSizeOf(invocation, semanticModel, context.CancellationToken))
            {
                continue;
            }

            var intPtrReplacement = CreateIntPtrReplacement(
                semanticModel,
                invocation.SpanStart);
            if (intPtrReplacement is not null)
            {
                var replacement = intPtrReplacement.Value;
                context.RegisterCodeFix(
                    CodeAction.Create(
                        Title,
                        cancellationToken => ReplaceAsync(
                            context.Document,
                            invocation,
                            replacement.Expression,
                            replacement.NamespaceToImport,
                            cancellationToken),
                        EquivalenceKey),
                    diagnostic);
            }

            var marshalReplacement = CreateMarshalReplacement(
                semanticModel,
                invocation);
            if (marshalReplacement is not null)
            {
                var replacement = marshalReplacement.Value;
                context.RegisterCodeFix(
                    CodeAction.Create(
                        MarshalTitle,
                        cancellationToken => ReplaceAsync(
                            context.Document,
                            invocation,
                            replacement.Expression,
                            replacement.NamespaceToImport,
                            cancellationToken),
                        MarshalEquivalenceKey),
                    diagnostic);
            }
        }
    }

    private static bool IsReferenceTypeSizeOf(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (semanticModel.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation)
        {
            return false;
        }

        var method = operation.TargetMethod;
        if (method.Name != "SizeOf"
            || !method.IsGenericMethod
            || method.ContainingType.ToDisplayString() != "System.Runtime.CompilerServices.Unsafe")
        {
            return false;
        }

        // Method.TypeArguments is never empty for a generic method. IsReferenceType
        // is true for a reference type argument and for a type parameter with a
        // class constraint; it is false for an unconstrained type parameter, whose
        // runtime instantiation decides the size.
        return method.TypeArguments[0].IsReferenceType;
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        InvocationExpressionSyntax invocation,
        ExpressionSyntax replacement,
        string? namespaceToImport,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        if (root is null)
        {
            return document;
        }

        var newRoot = root.ReplaceNode(invocation, replacement.WithTriviaFrom(invocation));
        if (namespaceToImport is not null && newRoot is CompilationUnitSyntax unit)
        {
            newRoot = UsingImportHelper.AddUsing(unit, namespaceToImport);
        }

        return document.WithSyntaxRoot(newRoot);
    }

    private static Replacement? CreateIntPtrReplacement(
        SemanticModel semanticModel,
        int position)
    {
        var intPtr = semanticModel.Compilation.GetTypeByMetadataName("System.IntPtr");
        if (intPtr is null
            || !intPtr.GetMembers("Size").OfType<IPropertySymbol>().Any(static property => property.IsStatic))
        {
            return null;
        }

        var resolution = UsingImportHelper.ResolveNamedType(
            semanticModel,
            position,
            intPtr,
            expressionReceiver: true);
        var expression = SyntaxFactory.ParseExpression($"{resolution.Text}.Size");

        if (resolution.NamespaceToImport is null)
        {
            var memberInfo = semanticModel.GetSpeculativeSymbolInfo(
                position,
                expression,
                SpeculativeBindingOption.BindAsExpression);

            if (memberInfo.Symbol is not IPropertySymbol { Name: "Size" } size
                || !SymbolEqualityComparer.Default.Equals(size.ContainingType, intPtr))
            {
                return null;
            }
        }

        return new Replacement(expression, resolution.NamespaceToImport);
    }

    private static Replacement? CreateMarshalReplacement(
        SemanticModel semanticModel,
        InvocationExpressionSyntax invocation)
    {
        var marshal = semanticModel.Compilation.GetTypeByMetadataName(
            "System.Runtime.InteropServices.Marshal");
        if (marshal is null || !HasGenericSizeOf(marshal))
        {
            return null;
        }

        string? typeArgumentList = GetTypeArgumentListText(invocation);
        if (typeArgumentList is null)
        {
            return null;
        }

        var resolution = UsingImportHelper.ResolveNamedType(
            semanticModel,
            invocation.SpanStart,
            marshal,
            expressionReceiver: true);
        var expression = SyntaxFactory.ParseExpression(
            $"{resolution.Text}.SizeOf{typeArgumentList}()");

        return new Replacement(expression, resolution.NamespaceToImport);
    }

    /// <summary>
    /// The BCL exposes a parameterless generic <c>SizeOf&lt;T&gt;()</c> overload;
    /// verifying it exists means the emitted replacement always binds, whatever
    /// the reference type argument is.
    /// </summary>
    private static bool HasGenericSizeOf(INamedTypeSymbol marshal)
    {
        foreach (ISymbol member in marshal.GetMembers("SizeOf"))
        {
            if (member is IMethodSymbol { MethodKind: MethodKind.Ordinary, Arity: 1 } method
                && method.Parameters.Length == 0
                && method.ReturnType.SpecialType == SpecialType.System_Int32)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The original type argument list (<c>&lt;T&gt;</c>), so the emitted call
    /// keeps the exact type the user wrote. The invocation is always a call to
    /// the single-type-parameter <c>SizeOf</c>.
    /// </summary>
    private static string? GetTypeArgumentListText(InvocationExpressionSyntax invocation)
    {
        GenericNameSyntax? genericName = invocation.Expression switch
        {
            GenericNameSyntax generic => generic,
            MemberAccessExpressionSyntax { Name: GenericNameSyntax generic } => generic,
            _ => null,
        };

        return genericName?.TypeArgumentList.ToString();
    }

    private readonly record struct Replacement(
        ExpressionSyntax Expression,
        string? NamespaceToImport);
}

