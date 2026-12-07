// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class NullabilityAttributeMisuseAnalyzerTests
    : BaseDiagnosticTests<NullabilityAttributeMisuseAnalyzer>
{
    [Test]
    public async Task NotOnBooleanMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public string? GetString() => null;
            }
            """);
    }

    [Test]
    public async Task NotNullWhenOnNonBooleanMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public string GetString([[|NotNullWhen(true)|]] string? value)
                {
                    return "value";
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenOnVoidMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void DoSomething([[|NotNullWhen(true)|]] string? value)
                {
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenOnBooleanMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public bool TryGetValue([NotNullWhen(true)] out string? value)
                {
                    value = "test";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWithInvalidMember_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [[|MemberNotNull("_nonexistent")|]]
                public void Initialize()
                {
                    _key = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWithValidMember_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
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
    public async Task MemberNotNullWhenOnNonBooleanMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _key;

                [[|MemberNotNullWhen(true, nameof(_key))|]]
                public void Initialize()
                {
                    _key = "value";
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
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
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
    public async Task MaybeNullWhenOnBooleanMethod_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public bool TryGetValue([MaybeNullWhen(false)] out string? value)
                {
                    value = null;
                    return false;
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenWithoutArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class NotNullWhenAttribute : Attribute
            {
            }

            public class Program
            {
                public bool TryGetValue([NotNullWhen] string? value)
                {
                    return value is not null;
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenWithNonBooleanArgument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class NotNullWhenAttribute : Attribute
            {
                public NotNullWhenAttribute(string value)
                {
                }
            }

            public class Program
            {
                public bool TryGetValue([[|NotNullWhen("yes")|]] string? value)
                {
                    return value is not null;
                }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenOnProperty_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class NotNullWhenAttribute : Attribute
            {
                public NotNullWhenAttribute(bool value)
                {
                }
            }

            public class Program
            {
                [[|NotNullWhen(true)|]]
                public string? Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task NotNullWhenInNestedType_ReportsDiagnostic()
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
                    public void Process([[|NotNullWhen(true)|]] string? value)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWithoutMemberNames_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class MemberNotNullAttribute : Attribute
            {
            }

            public class Program
            {
                private string? _value;

                [MemberNotNull]
                public void Initialize()
                {
                    _value = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWithEmptyMemberList_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _value;

                [[|MemberNotNull()|]]
                public void Initialize()
                {
                    _value = "value";
                }
            }
            """);
    }

    [Test]
    public async Task MemberNotNullWhenWithEmptyMemberList_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                private string? _value;

                [[|MemberNotNullWhen(true)|]]
                public bool TryInitialize()
                {
                    _value = "value";
                    return true;
                }
            }
            """);
    }

    [Test]
    public async Task NotNullIfNotNullOnProperty_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                [NotNullIfNotNull("value")]
                public string? Value { get; set; }
            }
            """);
    }

    [Test]
    public async Task NotNullIfNotNullWithEmptyParameterName_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class NotNullIfNotNullAttribute : Attribute
            {
                public NotNullIfNotNullAttribute(string parameterName)
                {
                }
            }

            public class Program
            {
                [NotNullIfNotNull("")]
                public string? GetValue(string? value)
                {
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task NotNullIfNotNullWithMissingParameter_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class NotNullIfNotNullAttribute : Attribute
            {
                public NotNullIfNotNullAttribute(string parameterName)
                {
                }
            }

            public class Program
            {
                [[|NotNullIfNotNull("missing")|]]
                public string? GetValue(string? value)
                {
                    return value;
                }
            }
            """);
    }

    [Test]
    public async Task DoesNotReturnIfWithBooleanArgument_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void ThrowIf([DoesNotReturnIf(true)] bool condition)
                {
                    if (condition)
                    {
                        throw new InvalidOperationException();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task DoesNotReturnIfWithNonBooleanArgument_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace Example;

            [AttributeUsage(AttributeTargets.Parameter)]
            public sealed class DoesNotReturnIfAttribute : Attribute
            {
                public DoesNotReturnIfAttribute(string condition)
                {
                }
            }

            public class Program
            {
                public void ThrowIf([[|DoesNotReturnIf("true")|]] bool condition)
                {
                    if (condition)
                    {
                        throw new InvalidOperationException();
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleMisuses_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;

            namespace Example;

            public class Program
            {
                public void First([[|NotNullWhen(true)|]] string? value)
                {
                }

                public void Second([[|MaybeNullWhen(true)|]] string? value)
                {
                }
            }
            """);
    }
}

