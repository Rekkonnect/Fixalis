// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Dentextist;
using Fixalis.Core.Utilities;
using Fixalis.Core.Utilities.General;
using Fixalis.InternalGenerators.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RoseLynn;
using System.Collections.Immutable;

namespace Fixalis.InternalGenerators;

#pragma warning disable RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[Generator]
#pragma warning restore RS1038 // Compiler extensions should be implemented in assemblies with compiler-provided references
[SsvRewrite]
public sealed class CommonTypeUnionGenerator : IIncrementalGenerator
{
    void IIncrementalGenerator.Initialize(IncrementalGeneratorInitializationContext context)
    {
        var provider = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Fixalis.InternalGenerators.Core.CommonTypeUnionAttribute",
            Filter,
            Transform)
            ;

        context.RegisterSourceOutput(provider, GenerateSource);
    }

    private void GenerateSource(
        SourceProductionContext context,
        ImmutableArray<CommonTypeUnionAttributeData> data)
    {
        var groups = data
            .GroupBy<CommonTypeUnionAttributeData, INamedTypeSymbol>(
                d => d.TargetType,
                SymbolEqualityComparer.Default);

        foreach (var group in groups)
        {
            var writer = new Writer();
            writer.AppendHeaderText();

            using (writer.AppendPartialType(group.Key))
            {
                var single = group.FirstOrDefault();
                if (single is not null)
                {
                    GenerateUnionType(writer, single);
                }
            }

            var result = writer.ToString();
            context.AddSource($"{group.Key.ToDisplayString()}.CommonTypeUnion.Extras.g.cs", result);
        }
    }

    private static void GenerateUnionType(
        Writer writer, CommonTypeUnionAttributeData attribute)
    {
        var discoverer = new CommonMembersDiscoverer(attribute.UnionTypes);

        writer.AppendUnionFields(attribute);

        var properties = discoverer.CommonProperties(attribute.Filters);
        foreach (var property in properties)
        {
            writer.WriteCommonProperty(property);
        }

        var events = discoverer.CommonEvents(attribute.Filters);
        foreach (var @event in events)
        {
            writer.WriteCommonEvent(@event);
        }

        writer.WriteConstructors(attribute);

        var methods = discoverer.CommonMethods(attribute.Filters);
        foreach (var method in methods)
        {
            writer.WriteCommonMethod(method);
        }

        writer.WriteImplicitConversions(attribute);
    }

    private ImmutableArray<CommonTypeUnionAttributeData> Transform(
        GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var target = context.TargetSymbol as INamedTypeSymbol;
        var model = context.SemanticModel;
        FixalisAssert.NotNull(target);

        return context.Attributes
            .Select(data => CommonTypeUnionAttributeData.Parse(
                target, data, model, cancellationToken))
            .WhereNotNull()
            .ToImmutableArray()
            ;
    }

    private static bool Filter(SyntaxNode node, CancellationToken token)
    {
        return true;
    }

    private sealed class Writer : CSharpCodeBuilder
    {
        public Writer()
            : base(' ', 4)
        {
        }

        public void AppendHeaderText()
        {
            const string header = """
                using Fixalis.Core.Utilities.General;


                """;

            AppendLine(header);
        }

        public TypeScope AppendPartialType(INamedTypeSymbol type)
        {
            var scope = new TypeScope(this, type);
            return scope;
        }

        public void AppendUnionFields(CommonTypeUnionAttributeData data)
        {
            var types = data.UnionTypes;

            AppendLine("private readonly object _object;");
            AppendLine();

            foreach (var type in types)
            {
                var name = type.Name;
                var qualifiedName = FullyQualifiedName(type);
                AppendLine($"public {qualifiedName}? {name}");
                if (type.TypeKind is TypeKind.Struct)
                {
                    AppendLine($"    => _object.AsStruct<{qualifiedName}>();");
                }
                else
                {
                    AppendLine($"    => _object as {qualifiedName};");
                }
                AppendLine();
            }
        }

        public void AppendDoubleLine()
        {
            AppendLine();
            AppendLine();
        }

        public void WriteCommonEvent(UnionCommonEvent @event)
        {
            WriteEventDeclaration(@event.ExampleCommon);
            using (EnterBracketBlock())
            {
                WriteEventAccessor("add", @event, "+=");
                WriteEventAccessor("remove", @event, "-=");
            }

            AppendLine();
        }

        private void WriteEventAccessor(
            string accessorKeyword,
            UnionCommonEvent @event,
            string assignmentOperator)
        {
            AppendLine(accessorKeyword);
            using (EnterBracketBlock())
            {
                foreach (var type in @event.ContainingTypes)
                {
                    string localName = $"union{type.Name}";
                    AppendLine($"if ({type.Name} is {{ }} {localName})");
                    using (EnterBracketBlock())
                    {
                        AppendLine($"{localName}.{@event.CommonName} {assignmentOperator} value;");
                    }
                }
            }
        }

        public void WriteCommonMethod(UnionCommonMethod method)
        {
            WriteMethodDeclaration(method.ExampleCommon);
            using (EnterBracketBlock())
            {
                WriteBody(method);
            }

            AppendLine();
        }

        public void WriteConstructors(CommonTypeUnionAttributeData data)
        {
            var generatedTypeName = data.TargetType.Name;

            foreach (var type in data.UnionTypes)
            {
                var qualifiedTypeName = FullyQualifiedName(type);
                WriteConstructorForType(generatedTypeName, qualifiedTypeName);
            }

            AppendLine();
        }

        private void WriteConstructorForType(
            string generatedTypeName,
            string qualifiedTypeName)
        {
            AppendLine($"public {generatedTypeName}(");
            AppendLine($"    {qualifiedTypeName} value)");
            AppendLine('{');
            AppendLine("    _object = value;");
            AppendLine('}');
        }

        public void WriteImplicitConversions(CommonTypeUnionAttributeData data)
        {
            var generatedTypeName = data.TargetType.Name;

            foreach (var type in data.UnionTypes)
            {
                var qualifiedTypeName = FullyQualifiedName(type);
                WriteImplicitConversionToType(generatedTypeName, qualifiedTypeName);
            }
        }

        private void WriteImplicitConversionToType(
            string generatedTypeName,
            string qualifiedTypeName)
        {
            AppendLine($"public static implicit operator {generatedTypeName}(");
            AppendLine($"    {qualifiedTypeName} value)");
            AppendLine('{');
            AppendLine("    return new(value);");
            AppendLine('}');
        }

        private static string FullyQualifiedName(ITypeSymbol type)
        {
            return $"global::{type.ToDisplayString()}";
        }

        private void WriteAccessibility(Accessibility accessibility)
        {
            var keyword = accessibility switch
            {
                Accessibility.Public => "public",
                Accessibility.Private => "private",
                Accessibility.Internal => "internal",
                Accessibility.Protected => "protected",
                Accessibility.ProtectedOrInternal => "protected internal",
                Accessibility.ProtectedAndInternal => "private protected",
                _ => string.Empty,
            };

            Append(keyword);
        }

        public void WriteCommonProperty(UnionCommonProperty property)
        {
            WritePropertyDeclaration(property.ExampleCommon);
            using (EnterBracketBlock())
            {
                AppendLine("get");
                using (EnterBracketBlock())
                {
                    WriteBody(property);
                }
            }

            AppendLine();
        }

        private void WritePropertyDeclaration(IPropertySymbol property)
        {
            WriteAccessibility(property.DeclaredAccessibility);
            Append(' ');
            Append(property.Type.ToDisplayString());
            Append(' ');
            Append(property.Name);
            AppendLine();
        }

        private void WriteEventDeclaration(IEventSymbol @event)
        {
            WriteAccessibility(@event.DeclaredAccessibility);
            Append(" event ");
            Append(@event.Type.ToDisplayString());
            Append(' ');
            Append(@event.Name);
            AppendLine();
        }

        private void WriteMethodDeclaration(IMethodSymbol method)
        {
            WriteAccessibility(method.DeclaredAccessibility);
            Append(' ');

            if (IsHashCodeOrToString(method))
            {
                Append("override ");
            }

            Append(method.ReturnType.ToDisplayString());
            Append(' ');
            Append(method.Name);
            if (method.IsGenericMethod)
            {
                Append('<');
                WriteTypeParameterList(method.TypeParameters);
                Append('>');
            }

            Append('(');
            WriteParameterList(method.Parameters);
            Append(')');
            AppendLine();
        }

        private static bool IsHashCodeOrToString(IMethodSymbol method)
        {
            return method is
                {
                    Parameters.IsDefaultOrEmpty: true,
                    Name: nameof(GetHashCode)
                        or nameof(ToString),
                }
                ;
        }

        private void WriteBody<TSymbol>(
            UnionCommonMember<TSymbol> commonMember)
            where TSymbol : ISymbol
        {
            var invocationExpression = GetInvocationExpression(commonMember);
            var invocationStyle = GetMemberInvocationStyle(commonMember);
            var types = commonMember.ContainingTypes;

            if (commonMember is UnionCommonMethod method)
            {
                WriteMethodOutParameters(method);
            }

            if (invocationStyle is MemberInvocationStyle.NullCoalescing)
            {
                WriteCoalescingReturnableValue(
                    invocationExpression, commonMember.CommonType, types);
            }
            else if (invocationStyle is MemberInvocationStyle.Statements)
            {
                WriteStatements(
                    invocationExpression, types);
            }
        }

        private void WriteMethodOutParameters(UnionCommonMethod method)
        {
            var outs = method.Parameters
                .Where(s => s.RefKind is RefKind.Out)
                .ToList();

            foreach (var @out in outs)
            {
                WriteDefaultOut(@out);
            }
        }

        private void WriteDefaultOut(IParameterSymbol parameter)
        {
            AppendLine($"{parameter.Name} = default;");
        }

        private void WriteStatements(
            string invocationExpression, IEnumerable<ITypeSymbol> types)
        {
            foreach (var type in types)
            {
                AppendLine($"{type.Name}?.{invocationExpression};");
            }
        }

        private void WriteCoalescingReturnableValue(
            string invocationExpression,
            ITypeSymbol commonType,
            IEnumerable<ITypeSymbol> types)
        {
            Append("return ");

            bool first = true;
            foreach (var type in types)
            {
                if (!first)
                {
                    Append("    ?? ");
                }

                AppendLine($"{type.Name}?.{invocationExpression}");
                first = false;
            }

            var needsCoalescing = NeedsDefaultCoalescing(commonType);
            if (needsCoalescing)
            {
                AppendLine("    ?? default");
            }

            AppendLine("    ;");
        }


        private static bool NeedsDefaultCoalescing(ITypeSymbol type)
        {
            return type is
            {
                IsValueType: true,
            };
        }

        private static MemberInvocationStyle GetMemberInvocationStyle<TSymbol>(
            UnionCommonMember<TSymbol> commonMember)
            where TSymbol : ISymbol
        {
            var type = commonMember.CommonType;
            if (type.SpecialType is SpecialType.System_Void)
            {
                return MemberInvocationStyle.Statements;
            }

            return MemberInvocationStyle.NullCoalescing;
        }

        private enum MemberInvocationStyle
        {
            Statements,
            NullCoalescing,
        }

        private static string GetInvocationExpression<TSymbol>(
            UnionCommonMember<TSymbol> commonMember)
            where TSymbol : ISymbol
        {
            if (commonMember is UnionCommonMethod method)
            {
                var typeParameterNames = method.ExampleCommon.TypeParameters
                    .Select(s => s.Name)
                    .ToList();

                var parameterNames = method.ExampleCommon.Parameters
                    .Select(ParameterPassExpression)
                    .ToList();

                const string commaSeparator = ", ";

                var typeParameterPart = string.Empty;
                if (typeParameterNames.Count > 0)
                {
                    typeParameterPart = $"<{string.Join(commaSeparator, typeParameterNames)}>";
                }

                var parameterPart = $"({string.Join(commaSeparator, parameterNames)})";

                return $"{method.CommonName}{typeParameterPart}{parameterPart}";
            }

            if (commonMember is UnionCommonProperty property)
            {
                return property.CommonName;
            }

            return string.Empty;
        }

        private static string ParameterPassExpression(IParameterSymbol parameter)
        {
            string prefix = parameter.RefKind switch
            {
                RefKind.In => "in ",
                RefKind.RefReadOnlyParameter => "in ",
                RefKind.Out => "out ",
                RefKind.Ref => "ref ",
                _ => string.Empty,
            };
            return $"{prefix}{parameter.Name}";
        }

        private void WriteParameterList(
            ImmutableArray<IParameterSymbol> parameters)
        {
            bool first = true;
            foreach (var parameter in parameters)
            {
                if (!first)
                {
                    Append(", ");
                }

                Append(parameter.ToDisplayString());
                first = false;
            }
        }

        private void WriteTypeParameterList(
            ImmutableArray<ITypeParameterSymbol> typeParameters)
        {
            bool first = true;
            foreach (var parameter in typeParameters)
            {
                if (!first)
                {
                    Append(", ");
                }

                Append(parameter.Name);
                first = false;
            }
        }

        public sealed class TypeScope : IDisposable
        {
            private readonly IndentedStringBuilder _builder;
            private int _nestingLevels;

            public TypeScope(IndentedStringBuilder builder, INamedTypeSymbol type)
            {
                _builder = builder;
                var initialNesting = builder.NestingLevel;
                InitializeForType(type);
                _nestingLevels = builder.NestingLevel - initialNesting;
            }

            private void InitializeForType(INamedTypeSymbol type)
            {
                var containingType = type.ContainingType;
                if (containingType is not null)
                {
                    InitializeForType(containingType);
                }
                else
                {
                    var containingNamespace = type.ContainingNamespace;
                    WriteNamespace(containingNamespace);
                }

                WriteType(type);
            }

            private void WriteNamespace(INamespaceSymbol @namespace)
            {
                if (@namespace.IsGlobalNamespace)
                    return;

                _builder.AppendLine(
                    $"""
                    namespace {@namespace.ToDisplayString()};

                    """);
            }

            private void WriteType(INamedTypeSymbol type)
            {
                var identifiableKind = type.GetIdentifiableSymbolKind();
                var typeKind = identifiableKind switch
                {
                    IdentifiableSymbolKind.Class => "class",
                    IdentifiableSymbolKind.Struct => "struct",
                    IdentifiableSymbolKind.Interface => "interface",
                    IdentifiableSymbolKind.RecordClass => "record class",
                    IdentifiableSymbolKind.RecordStruct => "record struct",
                    _ => throw new InvalidOperationException("Unsupported type kind."),
                };
                // Generic types are not supported
                _builder.AppendLine($"partial {typeKind} {type.Name}");
                _builder.AppendLine('{');
                _builder.IncrementNestingLevel();
            }

            public void Dispose()
            {
                for (int i = 0; i < _nestingLevels; i++)
                {
                    _builder.NestingLevel--;
                    _builder.AppendLine('}');
                }
            }
        }
    }

    private sealed record CommonMembersDiscoverer(
        ImmutableArray<ITypeSymbol> Types)
    {
        public ImmutableArray<UnionCommonProperty> CommonProperties(
            CommonTypeUnionMembersFilters filters)
        {
            var properties = FilterableSymbols<IPropertySymbol>();

            var commonPropertyGroups = ApplyFilters(
                groups:
                    from property in properties
                    where property.GetMethod is { DeclaredAccessibility: Accessibility.Public }
                    group property
                        by new { property.Name, property.Type }
                        into commonProperty
                    select commonProperty,
                filters);

            return commonPropertyGroups
                .Select(group => new UnionCommonProperty(group.ToImmutableArray()))
                .OrderBy(static s => s.CommonName)
                .ToImmutableArray()
                ;
        }

        public ImmutableArray<UnionCommonEvent> CommonEvents(
            CommonTypeUnionMembersFilters filters)
        {
            var events = FilterableSymbols<IEventSymbol>();

            var commonEventGroups = ApplyFilters(
                groups:
                    from @event in events
                    group @event
                        by new { @event.Name, @event.Type }
                        into commonEvent
                    select commonEvent,
                filters);

            return commonEventGroups
                .Select(group => new UnionCommonEvent(group.ToImmutableArray()))
                .OrderBy(static s => s.CommonName)
                .ToImmutableArray()
                ;
        }

        public ImmutableArray<UnionCommonMethod> CommonMethods(
            CommonTypeUnionMembersFilters filters)
        {
            var methods = FilterableSymbols<IMethodSymbol>();

            var commonMethodGroups = ApplyFilters(
                groups:
                    from method in methods
                    where method.MethodKind is MethodKind.Ordinary
                        && !method.IsStatic
                    group method
                        // This grouping is dangerous
                        by new
                        {
                            method.Name,
                            method.ReturnType,
                            TypeParameterCount = method.TypeParameters.Length,
                            ParameterTypes = method.Parameters.Select(s => s.Type)
                                .ToEquatableImmutableArray(),
                        }
                        into commonMethod
                    select commonMethod,
                filters);

            return commonMethodGroups
                .Select(group => new UnionCommonMethod(group.ToImmutableArray()))
                .OrderBy(static s => s.CommonName)
                .ToImmutableArray()
                ;
        }

        private IEnumerable<TSymbol> FilterableSymbols<TSymbol>()
            where TSymbol : ISymbol
        {
            return Types
                .SelectMany(static s => s.GetMembers<TSymbol>())
                .Where(static s => s.DeclaredAccessibility is Accessibility.Public)
                ;
        }

        private IEnumerable<IGrouping<TKey, TValue>> ApplyFilters<TKey, TValue>(
            IEnumerable<IGrouping<TKey, TValue>> groups,
            CommonTypeUnionMembersFilters filters)
        {
            if (filters.HasFlag(CommonTypeUnionMembersFilters.PartiallyCommon))
            {
                groups = groups
                    .Where(static s => s.Count() >= 2);
            }
            else if (filters.HasFlag(CommonTypeUnionMembersFilters.FullyCommon))
            {
                int targetCount = Types.Length;
                groups = groups
                    .Where(s => s.Count() == targetCount);
            }

            return groups;
        }
    }

    private abstract record UnionCommonMember<TMember>(
        ImmutableArray<TMember> Members)
        where TMember : ISymbol
    {
        public TMember ExampleCommon => Members.First();

        public string CommonName => ExampleCommon.Name;

        public ITypeSymbol CommonType => ExampleCommon.GetSymbolType()!;

        public IEnumerable<ITypeSymbol> ContainingTypes
            => Members.Select(static s => s.ContainingType);
    }

    private sealed record UnionCommonProperty(
        ImmutableArray<IPropertySymbol> Properties)
        : UnionCommonMember<IPropertySymbol>(Properties)
    {
        public ITypeSymbol ReturnType => ExampleCommon!.Type;
    }

    private sealed record UnionCommonEvent(
        ImmutableArray<IEventSymbol> Events)
        : UnionCommonMember<IEventSymbol>(Events)
    {
        public ITypeSymbol ReturnType => ExampleCommon!.Type;
    }

    private sealed record UnionCommonMethod(
        ImmutableArray<IMethodSymbol> Methods)
        : UnionCommonMember<IMethodSymbol>(Methods)
    {
        public ITypeSymbol ReturnType => ExampleCommon.ReturnType;

        public ImmutableArray<IParameterSymbol> Parameters
            => ExampleCommon.Parameters;

        public ImmutableArray<ITypeParameterSymbol> TypeParameters
            => ExampleCommon.TypeParameters;
    }

    // TODO: Use IncludedSymbols and ExcludedSymbols
    private sealed record CommonTypeUnionAttributeData(
        INamedTypeSymbol TargetType,
        ImmutableArray<ITypeSymbol> UnionTypes,
        CommonTypeUnionMembersFilters Filters,
        ImmutableArray<NameOrSymbolExpression> IncludedSymbols,
        ImmutableArray<NameOrSymbolExpression> ExcludedSymbols)
    {
        public static async Task<CommonTypeUnionAttributeData?> ParseAsync(
            INamedTypeSymbol targetType,
            AttributeData attributeData,
            SemanticModel semanticModel,
            CancellationToken cancellationToken)
        {
            var viewModel = await attributeData.ViewModelAsync(cancellationToken);
            return Parse(targetType, semanticModel, viewModel!);
        }

        public static CommonTypeUnionAttributeData? Parse(
            INamedTypeSymbol targetType,
            AttributeData attributeData,
            SemanticModel semanticModel,
            CancellationToken cancellationToken)
        {
            var viewModel = attributeData.ViewModel(cancellationToken);
            return Parse(targetType, semanticModel, viewModel!);
        }

        private static CommonTypeUnionAttributeData? Parse(
            INamedTypeSymbol targetType,
            SemanticModel semanticModel,
            AttributeDataViewModel viewModel)
        {
            var argumentsByName = viewModel!.ConstructorArguments
                .ToImmutableDictionary(s => s.Name);
                ;

            var evaluatable =
                argumentsByName.TryGetValue("unionTypes", out var unionTypesValue)
                & argumentsByName.TryGetValue("filters", out var filtersValue)
                ;

            if (!evaluatable)
            {
                return null;
            }

            var unionTypesConstant = unionTypesValue!.Value;
            var filtersConstant = filtersValue!.Value;
            if (unionTypesConstant.IsNull
                || unionTypesConstant.Kind is TypedConstantKind.Error
                || filtersConstant.IsNull
                || filtersConstant.Kind is TypedConstantKind.Error
                || filtersConstant.Value is null)
            {
                return null;
            }

            var types = unionTypesConstant.Values
                .Select(s => s.Value as ITypeSymbol)
                .OfType<ITypeSymbol>()
                .ToImmutableArray()
                ;

            if (types.Length is 0)
            {
                return null;
            }

            var filters = (CommonTypeUnionMembersFilters)filtersConstant.Value;

            argumentsByName.TryGetValue("includedNames", out var includedNamesValue);
            argumentsByName.TryGetValue("excludedNames", out var excludedNamesValue);

            var includedSymbols = NameOrSymbolExpression.GetNameExpressionList(
                includedNamesValue?.ArgumentSyntax as CSharpSyntaxNode, semanticModel);
            var excludedSymbols = NameOrSymbolExpression.GetNameExpressionList(
                excludedNamesValue?.ArgumentSyntax as CSharpSyntaxNode, semanticModel);

            return new CommonTypeUnionAttributeData(
                targetType, types, filters, includedSymbols, excludedSymbols);
        }
    }
}

