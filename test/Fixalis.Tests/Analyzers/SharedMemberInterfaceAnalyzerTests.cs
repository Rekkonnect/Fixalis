// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class SharedMemberInterfaceAnalyzerTests
    : BaseDiagnosticTests<SharedMemberInterfaceAnalyzer>
{
    [Test]
    public async Task TwoQualifyingTypes_ReportDiagnostic()
    {
        await TestCodeAsync(
            [
                new TestSourceFile(
                    "Alpha.cs",
                    """
                    namespace Example;

                    public class [|Alpha|]
                    {
                        public int Count { get; set; }
                        public string Label { get; set; } = "";
                        public void Add(int value) { }
                        public int GetTotal() => Count;
                        public void Clear() { }
                    }
                    """),
                new TestSourceFile(
                    "Beta.cs",
                    """
                    namespace Example;

                    public class [|Beta|]
                    {
                        public int Count { get; set; }
                        public string Label { get; set; } = "";
                        public void Add(int value) { }
                        public int GetTotal() => Count;
                        public void Clear() { }
                    }
                    """),
            ]);
    }

    [Test]
    public async Task Structs_ReportDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public struct [|Alpha|]
            {
                public int Count { get; set; }
                public string Label { get; set; }
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }

            public struct [|Beta|]
            {
                public int Count { get; set; }
                public string Label { get; set; }
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }
            """);
    }

    [Test]
    public async Task TooFewSharedMembers_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Alpha
            {
                public void Add(int value) { }
                public void Clear() { }
                public int GetTotal() => 0;
                public bool Contains(int value) => false;
                public void UniqueAlpha() { }
            }

            public class Beta
            {
                public void Add(int value) { }
                public void Clear() { }
                public int GetTotal() => 0;
                public bool Contains(int value) => false;
                public void UniqueBeta() { }
            }
            """);
    }

    [Test]
    public async Task LowSurfaceCoverage_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Alpha
            {
                public void Add(int value) { }
                public void Clear() { }
                public int GetTotal() => 0;
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void AlphaOnly1() { }
                public void AlphaOnly2() { }
                public void AlphaOnly3() { }
                public int AlphaOnly4 { get; set; }
                public string AlphaOnly5 { get; set; } = "";
            }

            public class Beta
            {
                public void Add(int value) { }
                public void Clear() { }
                public int GetTotal() => 0;
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void BetaOnly1() { }
                public void BetaOnly2() { }
                public void BetaOnly3() { }
                public int BetaOnly4 { get; set; }
                public string BetaOnly5 { get; set; } = "";
            }
            """);
    }

    [Test]
    public async Task CommonBase_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public abstract class CommonBase;

            public class Alpha : CommonBase
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }

            public class Beta : CommonBase
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }
            """);
    }

    [Test]
    public async Task ExistingInterface_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public interface ISharedContract
            {
                int Count { get; }
                string Label { get; }
                void Add(int value);
                int GetTotal();
                void Clear();
            }

            public class Alpha : ISharedContract
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }

            public class Beta : ISharedContract
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }
            """);
    }

    [Test]
    public async Task NoSharedMethods_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Alpha
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public bool Enabled { get; set; }
                public decimal Price { get; set; }
                public string Code { get; set; } = "";
            }

            public class Beta
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public bool Enabled { get; set; }
                public decimal Price { get; set; }
                public string Code { get; set; } = "";
            }
            """);
    }

    [Test]
    public async Task NoiseMembers_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Alpha
            {
                public int Id { get; set; }
                public string Name { get; set; } = "";
                public void Add(int value) { }
                public void Clear() { }
                public int GetTotal() => 0;
                public bool Contains(int value) => false;
            }

            public class Beta
            {
                public int Id { get; set; }
                public string Name { get; set; } = "";
                public void Add(int value) { }
                public void Clear() { }
                public int GetTotal() => 0;
                public bool Contains(int value) => false;
            }
            """);
    }

    [Test]
    public async Task NestedTypes_ReportDiagnostic()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class Container
            {
                public class [|Alpha|]
                {
                    public int Count { get; set; }
                    public string Label { get; set; } = "";
                    public void Add(int value) { }
                    public int GetTotal() => Count;
                    public void Clear() { }
                }

                public class [|Beta|]
                {
                    public int Count { get; set; }
                    public string Label { get; set; } = "";
                    public void Add(int value) { }
                    public int GetTotal() => Count;
                    public void Clear() { }
                }
            }
            """);
    }

    [Test]
    public async Task TwoGroups_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class [|Alpha|]
            {
                public int Count { get; set; }
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
                public bool Enabled { get; set; }
            }

            public class [|Beta|]
            {
                public int Count { get; set; }
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
                public bool Enabled { get; set; }
            }

            public class [|Gamma|]
            {
                public string Text { get; set; } = "";
                public void Write(string value) { }
                public int GetLength() => Text.Length;
                public void Reset() { }
                public long Serial { get; set; }
            }

            public class [|Delta|]
            {
                public string Text { get; set; } = "";
                public void Write(string value) { }
                public int GetLength() => Text.Length;
                public void Reset() { }
                public long Serial { get; set; }
            }
            """);
    }

    [Test]
    public async Task ThreeQualifyingTypes_ReportDiagnostics()
    {
        await TestCodeAsync(
            """
            namespace Example;

            public class [|Alpha|]
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }

            public class [|Beta|]
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }

            public class [|Gamma|]
            {
                public int Count { get; set; }
                public string Label { get; set; } = "";
                public void Add(int value) { }
                public int GetTotal() => Count;
                public void Clear() { }
            }
            """);
    }

    [Test]
    public async Task GeneratedTypes_NoDiagnostics()
    {
        await TestCodeAsync(
            [
                new TestSourceFile(
                    "Generated.g.cs",
                    """
                    // <auto-generated/>
                    namespace Example;

                    public partial class Alpha
                    {
                        public int Count { get; set; }
                        public string Label { get; set; } = "";
                        public void Add(int value) { }
                        public int GetTotal() => Count;
                        public void Clear() { }
                    }

                    public partial class Beta
                    {
                        public int Count { get; set; }
                        public string Label { get; set; } = "";
                        public void Add(int value) { }
                        public int GetTotal() => Count;
                        public void Clear() { }
                    }
                    """),
                new TestSourceFile(
                    "GeneratedPartial.cs",
                    """
                    namespace Example;

                    public partial class Alpha;
                    public partial class Beta;
                    """),
            ]);
    }
}

