// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Fixalis.CodeFixes;

/// <summary>
/// The type extraction offered for tuple shapes. The type is named after the
/// member or parameter that declares the shape, it is created in the deepest
/// common namespace of every usage (the placement rule
/// <c>MakeDynamicContractStaticCodeFix</c> already applies), and every usage of
/// the shape in the project is rewritten to it.
/// </summary>
internal static class TupleTypeExtraction
{
    public const string Title = "Extract a named record type (semantic safety unproven)";
    public const string EquivalenceKey = "ExtractNamedTupleType";

    private const string FallbackName = "Tuple";

    private static readonly Regex ItemNamePattern = new("^Item[1-9][0-9]*$", RegexOptions.Compiled);

    private static readonly SymbolDisplayFormat ElementTypeFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
            SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>
    /// Builds the solution rewrite for the shape that <paramref name="tupleType"/>
    /// describes, or returns <see langword="null"/> when the rewrite cannot be
    /// proven to keep the project compiling.
    /// </summary>
    public static async Task<Func<Task<Solution>>?> TryCreateApplyActionAsync(
        Document document,
        ITypeSymbol tupleType,
        SyntaxNode? reportedTypeNode,
        string hintName,
        CancellationToken cancellationToken)
    {
        var elementTypes = new List<ITypeSymbol>();
        if (!TryGetShape(tupleType, elementTypes, out bool isClassShape)
            || elementTypes.Count < 2
            || elementTypes.Any(static elementType => !IsExtractable(elementType)))
        {
            return null;
        }

        var scan = await ScanUsagesAsync(
            document,
            elementTypes,
            isClassShape,
            cancellationToken);
        if (scan is null)
        {
            return null;
        }

        if (reportedTypeNode is not null)
        {
            if (IsImplicitDeclaration(reportedTypeNode, out var initializer)
                && initializer is not TupleExpressionSyntax
                && !scan.HasDeclaredType)
            {
                return null;
            }

            var root = await document.GetSyntaxRootAsync(cancellationToken);
            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
            if (root is null || semanticModel is null)
            {
                return null;
            }

            var usages = scan.GetOrCreate(document.Id, root);
            usages.TypeNodes.Add(reportedTypeNode);
            scan.Track(usages, semanticModel, reportedTypeNode);
        }

        if (scan.Usages.Count is 0)
        {
            return null;
        }

        var elementNames = TupleFieldNameScorer.Score(
            elementTypes,
            [.. CollectHintedNames(tupleType, reportedTypeNode).Select(ToPropertyName)],
            hintName);

        string commonNamespaceName = GetCommonNamespaceName(
            scan.EnclosingTypes,
            scan.RequiresGlobalNamespace);
        var compilation = await document.Project.GetCompilationAsync(cancellationToken);
        string typeName = GetTypeName(compilation, commonNamespaceName, hintName);
        string lineEnding = await GetLineEndingAsync(document, cancellationToken);
        string typeText = BuildTypeText(
            typeName,
            commonNamespaceName,
            isClassShape,
            scan.RequiresPublic ? "public" : "internal",
            elementTypes,
            elementNames,
            lineEnding);
        string folder = GetNamespaceFolder(
            document.Project,
            scan.EnclosingTypes,
            commonNamespaceName);
        string fileName = typeName + ".cs";
        string filePath = folder.Length is 0
            ? fileName
            : Path.Combine(folder, fileName);
        var projectId = document.Project.Id;

        return () => Task.FromResult(ApplyChanges(
            document.Project.Solution,
            scan.Usages,
            typeName,
            elementNames,
            projectId,
            fileName,
            filePath,
            typeText));
    }

    private static Solution ApplyChanges(
        Solution solution,
        IReadOnlyDictionary<DocumentId, DocumentUsages> usages,
        string typeName,
        IReadOnlyList<string> elementNames,
        ProjectId projectId,
        string fileName,
        string filePath,
        string typeText)
    {
        foreach (var pair in usages)
        {
            var rewriter = new UsageRewriter(typeName, elementNames, pair.Value);
            if (rewriter.Visit(pair.Value.Root) is not { } newRoot)
            {
                return solution;
            }

            solution = solution.WithDocumentSyntaxRoot(pair.Key, newRoot);
        }

        return solution.AddDocument(
            DocumentId.CreateNewId(projectId),
            fileName,
            SourceText.From(typeText),
            filePath: filePath);
    }

    private static async Task<Scan?> ScanUsagesAsync(
        Document document,
        IReadOnlyList<ITypeSymbol> elementTypes,
        bool isClassShape,
        CancellationToken cancellationToken)
    {
        var scan = new Scan();

        foreach (var candidateDocument in document.Project.Documents)
        {
            var root = await candidateDocument.GetSyntaxRootAsync(cancellationToken);
            var semanticModel = await candidateDocument.GetSemanticModelAsync(cancellationToken);
            if (root is null || semanticModel is null)
            {
                continue;
            }

            foreach (var node in root.DescendantNodes())
            {
                var kind = Classify(
                    node,
                    semanticModel,
                    elementTypes,
                    isClassShape,
                    out int memberIndex,
                    out var target);

                if (kind is UsageKind.Unsupported)
                {
                    return null;
                }

                if (kind is UsageKind.None)
                {
                    continue;
                }

                var usages = scan.GetOrCreate(candidateDocument.Id, root);
                usages.Add(kind, target, memberIndex);
                scan.Track(usages, semanticModel, target);
            }
        }

        return scan;
    }

    private static UsageKind Classify(
        SyntaxNode node,
        SemanticModel semanticModel,
        IReadOnlyList<ITypeSymbol> elementTypes,
        bool isClassShape,
        out int memberIndex,
        out SyntaxNode target)
    {
        memberIndex = -1;
        target = node;

        switch (node)
        {
            case TupleTypeSyntax tupleTypeSyntax:
            {
                if (tupleTypeSyntax.Ancestors().OfType<TupleTypeSyntax>().Any())
                {
                    return UsageKind.None;
                }

                // A named record has no cast conversion from a tuple value.
                if (tupleTypeSyntax.Parent is CastExpressionSyntax)
                {
                    return UsageKind.Unsupported;
                }

                return !isClassShape
                    && Matches(semanticModel.GetTypeInfo(tupleTypeSyntax).Type, elementTypes, isClassShape)
                        ? UsageKind.Type
                        : UsageKind.None;
            }

            case GenericNameSyntax genericName:
            {
                string typeName = genericName.Identifier.ValueText;
                if (typeName is not ("ValueTuple" or "Tuple")
                    || (typeName is "Tuple") != isClassShape
                    || genericName.Parent is MemberAccessExpressionSyntax
                    || semanticModel.GetSymbolInfo(genericName).Symbol is not INamedTypeSymbol symbol)
                {
                    return UsageKind.None;
                }

                var flattened = new List<ITypeSymbol>();
                if (!TryGetShape(symbol, flattened, out _)
                    || !SequenceMatches(flattened, elementTypes))
                {
                    return UsageKind.None;
                }

                target = GetQualifiedReplacementNode(genericName);
                return UsageKind.Type;
            }

            case TupleExpressionSyntax literal:
            {
                if (isClassShape
                    || !Matches(semanticModel.GetTypeInfo(literal).ConvertedType, elementTypes, isClassShape))
                {
                    return UsageKind.None;
                }

                return CountLeaves(literal) == elementTypes.Count
                    ? UsageKind.Literal
                    : UsageKind.Unsupported;
            }

            case MemberAccessExpressionSyntax memberAccess:
            {
                var receiverType = semanticModel.GetTypeInfo(memberAccess.Expression).Type;
                if (!Matches(receiverType, elementTypes, isClassShape))
                {
                    return UsageKind.None;
                }

                int index = GetElementIndex(memberAccess, receiverType);
                if (index < 0)
                {
                    // A rest marker has no positional counterpart on the record.
                    return memberAccess.Name.Identifier.ValueText is "Rest"
                        ? UsageKind.Unsupported
                        : UsageKind.None;
                }

                if (IsUnsupportedWrite(memberAccess, isClassShape))
                {
                    return UsageKind.Unsupported;
                }

                memberIndex = index;
                return UsageKind.MemberAccess;
            }

            case InvocationExpressionSyntax invocation:
            {
                // A factory declared outside the rewritten project keeps its
                // tuple return type, so the extraction could not stay compiling.
                return semanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol method
                    && Matches(method.ReturnType, elementTypes, isClassShape)
                    && method.Locations.Any(static location => location.IsInMetadata)
                        ? UsageKind.Unsupported
                        : UsageKind.None;
            }
        }

        return UsageKind.None;
    }

    private static SyntaxNode GetQualifiedReplacementNode(GenericNameSyntax genericName)
    {
        SyntaxNode node = genericName;

        while (node.Parent
            is QualifiedNameSyntax { Right: var right } qualified
            && right == node
            || node.Parent is AliasQualifiedNameSyntax { Name: var name } alias && name == node)
        {
            node = node.Parent!;
        }

        return node;
    }

    private static bool IsUnsupportedWrite(
        MemberAccessExpressionSyntax memberAccess,
        bool isClassShape)
    {
        switch (memberAccess.Parent)
        {
            case ArgumentSyntax argument
                when !argument.RefOrOutKeyword.IsKind(SyntaxKind.None):
                return true;

            case RefExpressionSyntax:
                return true;

            // A record struct positional property is settable, a record class one
            // is not, and Tuple's members were read-only to begin with.
            case AssignmentExpressionSyntax assignment
                when assignment.Left == memberAccess:
                return isClassShape;

            case PrefixUnaryExpressionSyntax prefix
                when prefix.IsKind(SyntaxKind.PreIncrementExpression)
                || prefix.IsKind(SyntaxKind.PreDecrementExpression):
                return isClassShape;

            case PostfixUnaryExpressionSyntax postfix
                when postfix.IsKind(SyntaxKind.PostIncrementExpression)
                || postfix.IsKind(SyntaxKind.PostDecrementExpression):
                return isClassShape;
        }

        return false;
    }

    private static int GetElementIndex(
        MemberAccessExpressionSyntax memberAccess,
        ITypeSymbol? receiverType)
    {
        string name = memberAccess.Name.Identifier.ValueText;

        if (ItemNamePattern.IsMatch(name))
        {
            return int.Parse(name.Substring("Item".Length)) - 1;
        }

        if (receiverType is INamedTypeSymbol { IsTupleType: true } tupleType)
        {
            var elements = tupleType.TupleElements;
            for (int i = 0; i < elements.Length; i++)
            {
                if (elements[i].Name == name)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    /// <summary>
    /// The names the declaration already carries, including the names written on
    /// the initializer's tuple literal. A field declared as
    /// <c>(int, string) pair = (id: 1, text: "a")</c> therefore keeps <c>id</c>
    /// and <c>text</c>.
    /// </summary>
    public static IReadOnlyList<string?> CollectHintedNames(
        ITypeSymbol tupleType,
        SyntaxNode? reportedTypeNode)
    {
        var hints = new List<string?>();

        if (tupleType is INamedTypeSymbol { IsTupleType: true } namedTuple)
        {
            foreach (var element in namedTuple.TupleElements)
            {
                hints.Add(NormalizeHint(element.Name));
            }
        }

        if (reportedTypeNode is not null && GetInitializerLiteral(reportedTypeNode) is { } literal)
        {
            CollectLiteralHints(literal, hints, 0);
        }

        return hints;
    }

    private static int CollectLiteralHints(
        TupleExpressionSyntax literal,
        List<string?> hints,
        int startIndex)
    {
        int index = startIndex;

        foreach (var argument in literal.Arguments)
        {
            if (argument.Expression is TupleExpressionSyntax nested)
            {
                index = CollectLiteralHints(nested, hints, index);
                continue;
            }

            while (hints.Count <= index)
            {
                hints.Add(null);
            }

            if (hints[index] is null && argument.NameColon is not null)
            {
                hints[index] = NormalizeHint(argument.NameColon.Name.Identifier.ValueText);
            }

            index++;
        }

        return index;
    }

    private static string? NormalizeHint(string? name)
    {
        if (string.IsNullOrEmpty(name) || ItemNamePattern.IsMatch(name))
        {
            return null;
        }

        return name;
    }

    private static string? ToPropertyName(string? name)
    {
        if (name is null)
        {
            return null;
        }

        string trimmed = name.TrimStart('_');
        if (trimmed.Length is 0 || !SyntaxFacts.IsValidIdentifier(trimmed))
        {
            return null;
        }

        return char.ToUpperInvariant(trimmed[0]) + trimmed.Substring(1);
    }

    /// <summary>
    /// Names the extracted type after the member or parameter that declares the
    /// shape, so a parameter named <c>entry</c> yields <c>Entry</c> and a
    /// declaration inside a method falls back to the method name.
    /// </summary>
    public static string GetHintName(SyntaxNode node)
    {
        foreach (var ancestor in node.AncestorsAndSelf())
        {
            switch (ancestor)
            {
                case ParameterSyntax parameter:
                    return parameter.Identifier.ValueText;

                case VariableDeclarationSyntax declaration:
                    return declaration.Variables.FirstOrDefault()?.Identifier.ValueText
                        ?? FallbackName;

                case VariableDeclaratorSyntax declarator:
                    return declarator.Identifier.ValueText;

                case PropertyDeclarationSyntax property:
                    return property.Identifier.ValueText;

                case LocalFunctionStatementSyntax localFunction:
                    return localFunction.Identifier.ValueText;

                case MethodDeclarationSyntax method:
                    return method.Identifier.ValueText;

                case ForEachStatementSyntax forEachStatement:
                    return forEachStatement.Identifier.ValueText;

                case IndexerDeclarationSyntax:
                    return "Item";
            }
        }

        return FallbackName;
    }

    private static bool IsImplicitDeclaration(
        SyntaxNode reportedTypeNode,
        out ExpressionSyntax? initializer)
    {
        initializer = null;
        if (reportedTypeNode is not IdentifierNameSyntax { Identifier.ValueText: "var" })
        {
            return false;
        }

        if (reportedTypeNode.Parent is VariableDeclarationSyntax declaration)
        {
            initializer = declaration.Variables.FirstOrDefault()?.Initializer?.Value;
        }

        return true;
    }

    private static TupleExpressionSyntax? GetInitializerLiteral(SyntaxNode node)
    {
        foreach (var ancestor in node.AncestorsAndSelf())
        {
            ExpressionSyntax? expression = ancestor switch
            {
                VariableDeclarationSyntax declaration => declaration.Variables
                    .FirstOrDefault()?.Initializer?.Value,
                PropertyDeclarationSyntax property => property.Initializer?.Value
                    ?? property.ExpressionBody?.Expression,
                MethodDeclarationSyntax method => method.ExpressionBody?.Expression
                    ?? FindReturnedLiteral(method.Body),
                ArrowExpressionClauseSyntax arrow => arrow.Expression,
                ReturnStatementSyntax returnStatement => returnStatement.Expression,
                _ => null,
            };

            if (expression is not null)
            {
                return expression as TupleExpressionSyntax;
            }

            if (ancestor is BlockSyntax or AnonymousFunctionExpressionSyntax)
            {
                break;
            }
        }

        return null;
    }

    private static ExpressionSyntax? FindReturnedLiteral(BlockSyntax? body)
    {
        return body?.Statements
            .OfType<ReturnStatementSyntax>()
            .Select(static statement => statement.Expression)
            .FirstOrDefault(static expression => expression is not null);
    }

    private static int CountLeaves(TupleExpressionSyntax literal)
    {
        int count = 0;
        foreach (var argument in literal.Arguments)
        {
            count += argument.Expression is TupleExpressionSyntax nested
                ? CountLeaves(nested)
                : 1;
        }

        return count;
    }

    private static bool Matches(
        ITypeSymbol? type,
        IReadOnlyList<ITypeSymbol> elementTypes,
        bool isClassShape)
    {
        if (type is null)
        {
            return false;
        }

        var flattened = new List<ITypeSymbol>();
        return TryGetShape(type, flattened, out bool classShape)
            && classShape == isClassShape
            && SequenceMatches(flattened, elementTypes);
    }

    private static bool SequenceMatches(
        IReadOnlyList<ITypeSymbol> flattened,
        IReadOnlyList<ITypeSymbol> elementTypes)
    {
        if (flattened.Count != elementTypes.Count)
        {
            return false;
        }

        for (int i = 0; i < flattened.Count; i++)
        {
            if (!SymbolEqualityComparer.Default.Equals(flattened[i], elementTypes[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryGetShape(
        ITypeSymbol type,
        List<ITypeSymbol> elementTypes,
        out bool isClassShape)
    {
        isClassShape = false;

        if (type is not INamedTypeSymbol named)
        {
            return false;
        }

        if (named.IsTupleType)
        {
            return TryAddTupleElements(named, elementTypes);
        }

        if (IsValueTupleType(named))
        {
            return TryAddValueTupleArguments(named, elementTypes);
        }

        if (IsTupleClass(named))
        {
            isClassShape = true;
            elementTypes.AddRange(named.TypeArguments);
            return true;
        }

        return false;
    }

    private static bool TryAddTupleElements(
        INamedTypeSymbol tupleType,
        List<ITypeSymbol> elementTypes)
    {
        foreach (var element in tupleType.TupleElements)
        {
            if (!TryAddElement(element.Type, elementTypes))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryAddValueTupleArguments(
        INamedTypeSymbol valueTupleType,
        List<ITypeSymbol> elementTypes)
    {
        var arguments = valueTupleType.TypeArguments;

        for (int i = 0; i < arguments.Length; i++)
        {
            // The eighth argument of ValueTuple is the rest marker.
            if (i is 7
                && arguments[i] is INamedTypeSymbol { TypeArguments.Length: > 0 } rest
                && IsValueTupleType(rest))
            {
                if (!TryAddValueTupleArguments(rest, elementTypes))
                {
                    return false;
                }

                continue;
            }

            if (!TryAddElement(arguments[i], elementTypes))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryAddElement(ITypeSymbol elementType, List<ITypeSymbol> elementTypes)
    {
        if (elementType is INamedTypeSymbol { IsTupleType: true } nestedTuple)
        {
            return TryAddTupleElements(nestedTuple, elementTypes);
        }

        elementTypes.Add(elementType);
        return true;
    }

    private static bool IsValueTupleType(INamedTypeSymbol type)
    {
        return type.Name is "ValueTuple"
            && type.ContainingNamespace?.ToDisplayString() is "System";
    }

    private static bool IsTupleClass(INamedTypeSymbol type)
    {
        return type.Name is "Tuple"
            && type.ContainingNamespace?.ToDisplayString() is "System";
    }

    private static bool IsExtractable(ITypeSymbol type)
    {
        switch (type)
        {
            case ITypeParameterSymbol:
            case IPointerTypeSymbol:
            case IFunctionPointerTypeSymbol:
            case IErrorTypeSymbol:
                return false;

            case IArrayTypeSymbol arrayType:
                return IsExtractable(arrayType.ElementType);

            case INamedTypeSymbol { IsAnonymousType: true }:
                return false;

            case INamedTypeSymbol named:
                if (named.SpecialType is SpecialType.System_Void)
                {
                    return false;
                }

                if (named.IsTupleType)
                {
                    return named.TupleElements.All(static element => IsExtractable(element.Type));
                }

                return named.TypeArguments.All(IsExtractable);

            default:
                return true;
        }
    }

    /// <summary>
    /// The deepest namespace containing every usage. This mirrors the rule
    /// <c>MakeDynamicContractStaticCodeFix</c> applies to the caller types.
    /// </summary>
    private static string GetCommonNamespaceName(
        IReadOnlyList<INamedTypeSymbol> types,
        bool forceGlobalNamespace)
    {
        if (forceGlobalNamespace || types.Count is 0)
        {
            return "";
        }

        var namespaces = types
            .Select(static type => type.ContainingNamespace)
            .Where(static ns => ns is not null)
            .ToArray();

        if (namespaces.Length is 0 || namespaces.Any(static ns => ns.IsGlobalNamespace))
        {
            return "";
        }

        var segmentLists = namespaces.Select(GetNamespaceSegments).ToArray();
        int commonCount = segmentLists.Min(static segments => segments.Length);
        int shared = 0;
        while (shared < commonCount
            && segmentLists.All(segments => segments[shared] == segmentLists[0][shared]))
        {
            shared++;
        }

        return string.Join(".", segmentLists[0].Take(shared));
    }

    private static string[] GetNamespaceSegments(INamespaceSymbol ns)
    {
        return ns.IsGlobalNamespace
            ? []
            : ns.ToDisplayString().Split('.');
    }

    private static string GetTypeName(
        Compilation? compilation,
        string commonNamespaceName,
        string hintName)
    {
        string baseName = ToPropertyName(hintName) is { Length: > 0 } candidate
            ? candidate
            : FallbackName;

        var containingNamespace = ResolveNamespace(
            compilation?.GlobalNamespace,
            commonNamespaceName);

        string name = baseName;
        int suffix = 2;
        while (containingNamespace is not null
            && containingNamespace.GetTypeMembers(name).Length > 0)
        {
            name = baseName + suffix++;
        }

        return name;
    }

    private static INamespaceSymbol? ResolveNamespace(
        INamespaceSymbol? globalNamespace,
        string namespaceName)
    {
        if (globalNamespace is null)
        {
            return null;
        }

        var current = globalNamespace;
        foreach (string segment in namespaceName.Split(
            ['.'],
            StringSplitOptions.RemoveEmptyEntries))
        {
            var next = current.GetNamespaceMembers()
                .FirstOrDefault(member => member.Name == segment);
            if (next is null)
            {
                return current;
            }

            current = next;
        }

        return current;
    }

    private static async Task<string> GetLineEndingAsync(
        Document document,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken);
        return text.ToString().Contains("\r\n") ? "\r\n" : "\n";
    }

    private static string BuildTypeText(
        string typeName,
        string commonNamespaceName,
        bool isClassShape,
        string accessibility,
        IReadOnlyList<ITypeSymbol> elementTypes,
        IReadOnlyList<string> elementNames,
        string lineEnding)
    {
        var builder = new StringBuilder();

        if (commonNamespaceName.Length > 0)
        {
            builder.Append("namespace ")
                .Append(commonNamespaceName)
                .Append(';')
                .Append(lineEnding)
                .Append(lineEnding);
        }

        builder.Append(accessibility)
            .Append(' ')
            .Append(isClassShape ? "record class " : "record struct ")
            .Append(typeName)
            .Append('(');

        for (int i = 0; i < elementTypes.Count; i++)
        {
            if (i > 0)
            {
                builder.Append(", ");
            }

            builder.Append(elementTypes[i].ToDisplayString(ElementTypeFormat))
                .Append(' ')
                .Append(elementNames[i]);
        }

        builder.Append(");").Append(lineEnding);
        return builder.ToString();
    }

    private static string GetNamespaceFolder(
        Project project,
        IReadOnlyList<INamedTypeSymbol> types,
        string commonNamespaceName)
    {
        int commonSegments = commonNamespaceName.Length is 0
            ? 0
            : commonNamespaceName.Split('.').Length;

        foreach (var type in types)
        {
            var reference = type.DeclaringSyntaxReferences.FirstOrDefault();
            var typeDocument = reference is null
                ? null
                : project.Solution.GetDocument(reference.SyntaxTree);
            string? filePath = typeDocument?.FilePath;
            if (string.IsNullOrEmpty(filePath))
            {
                continue;
            }

            string? directory = Path.GetDirectoryName(filePath);
            if (directory is null)
            {
                continue;
            }

            int extraSegments = Math.Max(
                0,
                GetNamespaceSegments(type.ContainingNamespace).Length - commonSegments);
            for (int i = 0; i < extraSegments && directory is not null; i++)
            {
                directory = Path.GetDirectoryName(directory);
            }

            if (!string.IsNullOrEmpty(directory))
            {
                return directory!;
            }
        }

        return "";
    }

    private enum UsageKind
    {
        None,
        Type,
        Literal,
        MemberAccess,
        Unsupported,
    }

    private sealed class DocumentUsages(SyntaxNode root)
    {
        public SyntaxNode Root { get; } = root;

        public HashSet<SyntaxNode> TypeNodes { get; } = [];

        public HashSet<SyntaxNode> LiteralNodes { get; } = [];

        public Dictionary<SyntaxNode, int> MemberIndices { get; } = [];

        public void Add(UsageKind kind, SyntaxNode node, int memberIndex)
        {
            switch (kind)
            {
                case UsageKind.Type:
                    TypeNodes.Add(node);
                    break;

                case UsageKind.Literal:
                    LiteralNodes.Add(node);
                    break;

                case UsageKind.MemberAccess:
                    MemberIndices[node] = memberIndex;
                    break;
            }
        }
    }

    private sealed class Scan
    {
        public Dictionary<DocumentId, DocumentUsages> Usages { get; } = [];

        public List<INamedTypeSymbol> EnclosingTypes { get; } = [];

        public bool RequiresPublic { get; private set; }

        public bool RequiresGlobalNamespace { get; private set; }

        public bool HasDeclaredType { get; private set; }

        public DocumentUsages GetOrCreate(DocumentId documentId, SyntaxNode root)
        {
            if (!Usages.TryGetValue(documentId, out var usages))
            {
                usages = new DocumentUsages(root);
                Usages[documentId] = usages;
            }

            return usages;
        }

        public void Track(
            DocumentUsages usages,
            SemanticModel semanticModel,
            SyntaxNode node)
        {
            HasDeclaredType |= usages.TypeNodes.Contains(node);

            var enclosingType = GetEnclosingType(semanticModel, node);
            if (enclosingType is null)
            {
                RequiresGlobalNamespace = true;
            }
            else if (!EnclosingTypes.Any(existing =>
                SymbolEqualityComparer.Default.Equals(existing, enclosingType)))
            {
                EnclosingTypes.Add(enclosingType);
            }

            if (GetSignatureAccessibility(node) is "public")
            {
                RequiresPublic = true;
            }
        }
    }

    private static INamedTypeSymbol? GetEnclosingType(
        SemanticModel semanticModel,
        SyntaxNode node)
    {
        for (var symbol = semanticModel.GetEnclosingSymbol(node.SpanStart);
            symbol is not null;
            symbol = symbol.ContainingSymbol)
        {
            if (symbol is INamedTypeSymbol namedType)
            {
                return namedType.DeclaringSyntaxReferences.Length > 0
                    ? namedType
                    : null;
            }
        }

        return null;
    }

    private static string? GetSignatureAccessibility(SyntaxNode node)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            switch (current)
            {
                case BlockSyntax
                    or ArrowExpressionClauseSyntax
                    or EqualsValueClauseSyntax
                    or AccessorDeclarationSyntax
                    or AnonymousFunctionExpressionSyntax:
                    return null;

                case BaseTypeDeclarationSyntax:
                    return "public";

                case MemberDeclarationSyntax member:
                    return HasPublicSurface(member) ? "public" : "internal";
            }
        }

        return "public";
    }

    private static bool HasPublicSurface(MemberDeclarationSyntax member)
    {
        if (member.Modifiers.Any(static modifier =>
            modifier.IsKind(SyntaxKind.PublicKeyword)
            || modifier.IsKind(SyntaxKind.ProtectedKeyword)))
        {
            return true;
        }

        bool hasAccessibilityModifier = member.Modifiers.Any(static modifier =>
            modifier.IsKind(SyntaxKind.PrivateKeyword)
            || modifier.IsKind(SyntaxKind.InternalKeyword)
            || modifier.IsKind(SyntaxKind.ProtectedKeyword));

        return !hasAccessibilityModifier
            && member.Ancestors().OfType<InterfaceDeclarationSyntax>().Any();
    }

    private sealed class UsageRewriter(
        string typeName,
        IReadOnlyList<string> elementNames,
        DocumentUsages usages)
        : CSharpSyntaxRewriter
    {
        public override SyntaxNode? Visit(SyntaxNode? node)
        {
            if (node is null)
            {
                return null;
            }

            if (usages.TypeNodes.Contains(node))
            {
                return SyntaxFactory.ParseTypeName(typeName).WithTriviaFrom(node);
            }

            if (node is TupleExpressionSyntax literal && usages.LiteralNodes.Contains(node))
            {
                return CreateConstruction(literal);
            }

            if (node is MemberAccessExpressionSyntax memberAccess
                && usages.MemberIndices.TryGetValue(node, out int memberIndex))
            {
                var visited = (MemberAccessExpressionSyntax)base.Visit(memberAccess)!;
                return visited.WithName(
                    SyntaxFactory.IdentifierName(elementNames[memberIndex])
                        .WithTriviaFrom(visited.Name));
            }

            return base.Visit(node);
        }

        private ObjectCreationExpressionSyntax CreateConstruction(TupleExpressionSyntax literal)
        {
            var arguments = new List<ArgumentSyntax>();
            CollectArguments(literal, arguments);

            var separators = Enumerable.Range(1, Math.Max(0, arguments.Count - 1))
                .Select(static _ => SyntaxFactory.Token(SyntaxKind.CommaToken)
                    .WithTrailingTrivia(SyntaxFactory.Space))
                .ToArray();

            return SyntaxFactory.ObjectCreationExpression(
                    SyntaxFactory.ParseTypeName(typeName))
                .WithArgumentList(
                    SyntaxFactory.ArgumentList(
                        SyntaxFactory.SeparatedList(arguments, separators)))
                .WithTriviaFrom(literal);
        }

        private void CollectArguments(
            TupleExpressionSyntax literal,
            List<ArgumentSyntax> arguments)
        {
            foreach (var argument in literal.Arguments)
            {
                if (argument.Expression is TupleExpressionSyntax nested)
                {
                    CollectArguments(nested, arguments);
                    continue;
                }

                var rewritten = (ExpressionSyntax?)Visit(argument.Expression)
                    ?? argument.Expression;
                arguments.Add(SyntaxFactory.Argument(rewritten));
            }
        }
    }
}

