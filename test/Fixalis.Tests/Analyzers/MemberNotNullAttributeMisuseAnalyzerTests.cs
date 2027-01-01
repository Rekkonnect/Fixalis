// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class MemberNotNullAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<MemberNotNullAttributeMisuseAnalyzer>
{
    [Test]
    public async Task InvalidMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNull({|FXL0087:"_nonexistent"|})]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task ValidMember_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNull(nameof(_key))]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task ConstantMemberNameArgument_ReportsOnArgumentExpression()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private const string Missing = "missing";
                private string? _key;

                [MemberNotNull({|FXL0087:Missing|})]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenUnknownMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNullWhen(true, {|FXL0087:"_missing"|})]
                public bool TryInitialize()
                {
                    _key = "value";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task ParamsArrayElement_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNull(nameof(_key), {|FXL0087:"_missing"|})]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task ArrayCreationElement_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNull(new string[] { nameof(_key), {|FXL0087:"_missing"|} })]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task ImplicitArrayCreationElement_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNull(new[] { nameof(_key), {|FXL0087:"_missing"|} })]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MultipleUnknownMembers_ReportsEachArgument()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [MemberNotNull({|FXL0087:"_first"|}, {|FXL0087:"_second"|})]
                public void Initialize()
                {
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenOnNonBooleanMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNullWhen(true, nameof(_key))]
                public void {|FXL0109:Initialize|}()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenOnNonBooleanMethodWithUnknownMember_ReportsOnMethodIdentifier()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [MemberNotNullWhen(true, "_missing")]
                public void {|FXL0109:Initialize|}()
                {
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenNamedArguments_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNullWhen(returnValue: true, members: {|FXL0087:"_missing"|})]
                public bool TryInitialize()
                {
                    _key = "value";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenOnBooleanMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [MemberNotNullWhen(true, nameof(_key))]
                public bool TryInitialize()
                {
                    _key = "value";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task EmptyMemberList_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _value;

                [{|FXL0110:MemberNotNull|}()]
                public void Initialize()
                {
                    _value = "value";
                }
            }
            """);
    }

    [Test]
    public async Task EmptyMemberNotNullWhenList_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _value;

                [{|FXL0110:MemberNotNullWhen|}(true)]
                public bool TryInitialize()
                {
                    _value = "value";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task StaticMemberMatches_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private static string? _key;

                [MemberNotNull(nameof(_key))]
                public static void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task NestedType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Outer
            {
                public class Inner
                {
                    private string? _key;

                    [MemberNotNull({|FXL0087:"_missing"|})]
                    public void Initialize()
                    {
                        _key = "value";
                    }
                }
            }
            """);
    }

    [Test]
    public async Task TwoMethods_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [MemberNotNull({|FXL0087:"_first"|})]
                public void InitializeFirst()
                {
                }

                [MemberNotNull({|FXL0087:"_second"|})]
                public void InitializeSecond()
                {
                }
            }
            """);
    }

    [Test]
    public async Task OtherCodeAnalysisAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [return: MaybeNull]
                public string? GetValue()
                {
                    return null;
                }
            }
            """);
    }

    [Test]
    public async Task OtherNamespaceAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            public class Program
            {
                [Obsolete]
                public void Initialize()
                {
                }
            }
            """);
    }

    [Test]
    public async Task OtherCodeAnalysisNamespaceAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [DoesNotReturn]
                public void Initialize()
                {
                }
            }
            """);
    }
}

