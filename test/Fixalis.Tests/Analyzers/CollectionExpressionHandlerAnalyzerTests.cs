// SPDX-FileCopyrightText: 2025-2027 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class CollectionExpressionHandlerAnalyzerTests
    : BaseDiagnosticTests<CollectionExpressionHandlerAnalyzer>
{
    [Test]
    public async Task ValidBuilder_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;

            namespace Example;

            [CollectionBuilder(typeof(MyCollectionBuilder), "Create")]
            public class MyCollection : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => throw new NotImplementedException();
                IEnumerator IEnumerable.GetEnumerator() => throw new NotImplementedException();
            }

            public static class MyCollectionBuilder
            {
                public static MyCollection Create(ReadOnlySpan<int> items) => new();
            }

            public class Consumer
            {
                public MyCollection Values { get; } = [1, 2, 3];
            }
            """);
    }

    [Test]
    public async Task BuilderMethodNotStatic_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class MyCollectionBuilder
            {
                public MyCollection {|FXL0076:Create|}(ReadOnlySpan<int> items) => new();
            }

            [CollectionBuilder(typeof(MyCollectionBuilder), "Create")]
            public class MyCollection : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => throw new NotImplementedException();
                IEnumerator IEnumerable.GetEnumerator() => throw new NotImplementedException();
            }
            """);
    }

    [Test]
    public async Task BuilderMethodReturnsDifferentType_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;

            namespace Example;

            public static class MyCollectionBuilder
            {
                public static object {|FXL0076:Create|}(ReadOnlySpan<int> items) => new object();
            }

            [CollectionBuilder(typeof(MyCollectionBuilder), "Create")]
            public class MyCollection : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => throw new NotImplementedException();
                IEnumerator IEnumerable.GetEnumerator() => throw new NotImplementedException();
            }
            """);
    }

    [Test]
    public async Task PublicAddWithoutEnumerable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class {|FXL0111:Bag|}
            {
                public void Add(int value) { }
            }
            """);
    }

    [Test]
    public async Task BuilderMethodMissing_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;

            namespace Example;

            public static class MyCollectionBuilder
            {
                public static MyCollection Build(ReadOnlySpan<int> items) => new();
            }

            [CollectionBuilder(typeof(MyCollectionBuilder), "Create")]
            public class MyCollection : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => throw new NotImplementedException();
                IEnumerator IEnumerable.GetEnumerator() => throw new NotImplementedException();
            }
            """);
    }

    [Test]
    public async Task InterfaceWithAdd_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public interface IAdder
            {
                void Add(int value);
            }
            """);
    }

    [Test]
    public async Task EnumerableWithAdd_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;

            namespace Example;

            public class Bag : IEnumerable
            {
                public void Add(int value) { }

                public IEnumerator GetEnumerator() => throw new NotImplementedException();
            }
            """);
    }

    [Test]
    public async Task PrivateAdd_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Bag
            {
                private void Add(int value) { }
            }
            """);
    }

    [Test]
    public async Task AbstractTypeWithPublicAdd_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public abstract class BuilderBase
            {
                public void Add(int value) { }
            }
            """);
    }

    [Test]
    public async Task StaticAdd_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Bag
            {
                public static void Add(int value) { }
            }
            """);
    }

    [Test]
    public async Task NestedTypePublicAddWithoutEnumerable_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Container
            {
                public class {|FXL0111:NestedBag|}
                {
                    public void Add(string value) { }
                }
            }
            """);
    }

    [Test]
    public async Task BuilderAndAddMisuse_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;

            namespace Example;

            public class BrokenBuilder
            {
                public BrokenCollection {|FXL0076:Create|}(ReadOnlySpan<int> items) => new();
            }

            [CollectionBuilder(typeof(BrokenBuilder), "Create")]
            public class BrokenCollection : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => throw new NotImplementedException();
                IEnumerator IEnumerable.GetEnumerator() => throw new NotImplementedException();
            }

            public class {|FXL0111:Bag|}
            {
                public void Add(int value) { }
            }
            """);
    }

    [Test]
    public async Task BuilderShape_ReportsFXL0076()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0076", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;

            namespace Example;

            public static class MyCollectionBuilder
            {
                public static object {|#0:Create|}(ReadOnlySpan<int> items) => new object();
            }

            [CollectionBuilder(typeof(MyCollectionBuilder), "Create")]
            public class MyCollection : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => throw new NotImplementedException();
                IEnumerator IEnumerable.GetEnumerator() => throw new NotImplementedException();
            }
            """);
    }

    [Test]
    public async Task PublicAdd_ReportsFXL0111()
    {
        Test.ExpectedDiagnostics.Add(
            new DiagnosticResult("FXL0111", DiagnosticSeverity.Warning).WithLocation(0));

        await TestCodeAsync(
            """
            namespace Example;

            public class {|#0:Bag|}
            {
                public void Add(int value) { }
            }
            """);
    }
}

