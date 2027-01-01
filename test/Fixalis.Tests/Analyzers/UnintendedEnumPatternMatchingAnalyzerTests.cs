// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class UnintendedEnumPatternMatchingAnalyzerTests
    : BaseDiagnosticTests<UnintendedEnumPatternMatchingAnalyzer>
{
    [Test]
    public async Task EnumValueIsEnum_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
                Green,
            }

            public class Program
            {
                public void Check(Color value)
                {
                    if (value is [|Enum|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task EnumValueIsQualifiedEnum_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color value)
                {
                    if (value is [|System.Enum|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NullableEnumValueIsEnum_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color? value)
                {
                    if (value is [|Enum|])
                    {
                    }
                }
            }
            """);
    }


    [Test]
    public async Task ObjectValueIsEnum_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is Enum)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task EnumValueIsConcreteEnum_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color value)
                {
                    if (value is Color)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task StringValueIsEnum_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(string value)
                {
                    if (value is Enum)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleEnumChecks_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
            }

            public class Program
            {
                public void Check(Color first, Color second)
                {
                    if (first is [|Enum|])
                    {
                    }

                    if (second is [|Enum|])
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ObjectValueIsObject_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                public void Check(object value)
                {
                    if (value is object)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task PropertyPatternEnumOnEnumMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum TypeKind
            {
                Class,
                Enum,
            }

            public interface ITypeSymbol
            {
                TypeKind TypeKind { get; }
            }

            public interface INamedTypeSymbol : ITypeSymbol
            {
            }

            public class Program
            {
                public void Check(ITypeSymbol type)
                {
                    if (type is INamedTypeSymbol { TypeKind: [|Enum|] })
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task PropertyPatternQualifiedEnumOnEnumMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum TypeKind
            {
                Class,
                Enum,
            }

            public interface ITypeSymbol
            {
                TypeKind TypeKind { get; }
            }

            public interface INamedTypeSymbol : ITypeSymbol
            {
            }

            public class Program
            {
                public void Check(ITypeSymbol type)
                {
                    if (type is INamedTypeSymbol { TypeKind: [|System.Enum|] })
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task NestedPropertyPatternEnumOnEnumMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum TypeKind
            {
                Class,
                Enum,
            }

            public sealed class TypeSymbol
            {
                public TypeKind TypeKind { get; }
            }

            public sealed class SymbolInfo
            {
                public TypeSymbol? Type { get; }
            }

            public class Program
            {
                public void Check(SymbolInfo info)
                {
                    if (info is { Type: { TypeKind: [|Enum|] } })
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task PropertyPatternEnumMemberConstant_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum TypeKind
            {
                Class,
                Enum,
            }

            public interface ITypeSymbol
            {
                TypeKind TypeKind { get; }
            }

            public interface INamedTypeSymbol : ITypeSymbol
            {
            }

            public class Program
            {
                public void Check(ITypeSymbol type)
                {
                    if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum })
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task EnumValueIsEnumMember_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public enum Color
            {
                Red,
                Green,
            }

            public class Program
            {
                public void Check(Color value)
                {
                    if (value is Color.Red)
                    {
                    }
                }
            }
            """);
    }
}

