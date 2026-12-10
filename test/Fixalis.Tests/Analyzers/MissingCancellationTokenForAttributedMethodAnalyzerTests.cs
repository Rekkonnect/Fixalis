// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class MissingCancellationTokenForAttributedMethodAnalyzerTests
    : BaseDiagnosticTests<MissingCancellationTokenForAttributedMethodAnalyzer>
{
    [Test]
    public async Task MissingCancellationToken_TestAttribute_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using NUnit.Framework;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Tests
                {
                    [Test]
                    public void [|One|]()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_TestFixtureAttributeOnMethod_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Tests
                {
                    [NUnit.Framework.TestFixture]
                    public void [|Two|]()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_NestedTypeTest_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Outer
                {
                    public class Inner
                    {
                        [NUnit.Framework.Test]
                        public void [|Nested|]()
                        {
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_NoAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Tests
                {
                    public void Three()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_OtherAttribute_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Tests
                {
                    [Obsolete]
                    public void Four()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_XunitFact_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Xunit
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class FactAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Tests
                {
                    [Xunit.Fact]
                    public void Five()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_ExistingCancellationToken_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Threading;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Tests
                {
                    [NUnit.Framework.Test]
                    public void Six(CancellationToken token)
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_TestFixtureOnClass_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                [NUnit.Framework.TestFixture]
                public class Tests
                {
                    public void Seven()
                    {
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MissingCancellationToken_MultipleAttributedMethods_ReportsDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;

            namespace NUnit.Framework
            {
                [AttributeUsage(AttributeTargets.Method)]
                public sealed class TestAttribute : Attribute
                {
                }

                [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
                public sealed class TestFixtureAttribute : Attribute
                {
                }
            }

            namespace Example
            {
                public class Tests
                {
                    [NUnit.Framework.Test]
                    public void [|Eight|]()
                    {
                    }

                    [NUnit.Framework.TestFixture]
                    public void [|Nine|]()
                    {
                    }
                }
            }
            """);
    }
}

