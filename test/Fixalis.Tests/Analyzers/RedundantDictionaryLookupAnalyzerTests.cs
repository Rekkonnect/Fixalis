// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Analyzers;

namespace Fixalis.Tests.Analyzers;

[InheritsTests]
public sealed class RedundantDictionaryLookupAnalyzerTests
    : BaseDiagnosticTests<RedundantDictionaryLookupAnalyzer>
{
    [Test]
    public async Task ContainsKeyFollowedByAdd_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    if (!dictionary.ContainsKey(key))
                    {
                        [|dictionary.Add(key, 1)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyFollowedByRemove_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    if (dictionary.ContainsKey(key))
                    {
                        [|dictionary.Remove(key)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task KeysContainsFollowedByAdd_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    if (!dictionary.Keys.Contains(key))
                    {
                        [|dictionary.Add(key, 1)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task HashSetContainsFollowedByAdd_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(HashSet<string> set, string key)
                {
                    if (!set.Contains(key))
                    {
                        [|set.Add(key)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task HashSetContainsFollowedByRemove_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(HashSet<string> set, string key)
                {
                    if (set.Contains(key))
                    {
                        [|set.Remove(key)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyInNestedBlock_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    if (!dictionary.ContainsKey(key))
                    {
                        if (key.Length > 0)
                        {
                            [|dictionary.Add(key, 1)|];
                        }
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKey_DifferentReceiver_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> first, Dictionary<string, int> second, string key)
                {
                    if (!first.ContainsKey(key))
                    {
                        second.Add(key, 1);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task AddWithoutContainsKey_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    dictionary.Add(key, 1);
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKey_NoMutation_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    if (dictionary.ContainsKey(key))
                    {
                        _ = key.Length;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ListAdd_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(List<int> values)
                {
                    values.Add(1);
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyFollowedByAddInWhileCondition_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    while (!dictionary.ContainsKey(key))
                    {
                        [|dictionary.Add(key, 1)|];
                        break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyFollowedByAddInDoWhileCondition_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    do
                    {
                        [|dictionary.Add(key, 1)|];
                    }
                    while (!dictionary.ContainsKey(key));
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyFollowedByAddInForCondition_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    for (; !dictionary.ContainsKey(key); )
                    {
                        [|dictionary.Add(key, 1)|];
                        break;
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyOnNonDictionary_ReportsNoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(List<string> values, string key)
                {
                    if (values.Contains(key))
                    {
                        values.Remove(key);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task HashSetContains_DifferentReceiver_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(HashSet<string> first, HashSet<string> second, string key)
                {
                    if (!first.Contains(key))
                    {
                        second.Add(key);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task KeysContainsOnNonDictionary_ReportsNoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(List<string> values, string key)
                {
                    if (values.Contains(key))
                    {
                        values.Remove(key);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyOnLocalDictionary_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(string key)
                {
                    var dictionary = new Dictionary<string, int>();
                    if (!dictionary.ContainsKey(key))
                    {
                        [|dictionary.Add(key, 1)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ContainsKeyOnFieldDictionary_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                private readonly Dictionary<string, int> _dictionary = new();

                public void Process(string key)
                {
                    if (!_dictionary.ContainsKey(key))
                    {
                        [|_dictionary.Add(key, 1)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task ListAddWithoutContainsKey_NoDiagnostics()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(List<int> values)
                {
                    values.Add(1);
                    values.RemoveAt(0);
                }
            }
            """);
    }

    [Test]
    public async Task DictionaryProperty_ContainsKeyThenAdd_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public Dictionary<string, int> Values { get; } = new();

                public void Process(string key)
                {
                    if (!Values.ContainsKey(key))
                    {
                        [|Values.Add(key, 1)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task DictionaryKeys_ContainsThenAdd_ReportsDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    if (dictionary.Keys.Contains(key))
                    {
                        [|dictionary.Add(key, 1)|];
                    }
                }
            }
            """);
    }

    [Test]
    public async Task CustomTypeContainsKey_ReportsNoDiagnostic()
    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class CustomLookup
            {
                public bool ContainsKey(string key) => true;

                public void Add(string key, int value)
                {
                }
            }

            public class Program
            {
                public void Process(CustomLookup lookup, string key)
                {
                    if (!lookup.ContainsKey(key))
                    {
                        lookup.Add(key, 1);
                    }
                }
            }
            """);
    }

    [Test]
    public async Task MultipleRedundantLookups_ReportsDiagnostics()    {
        await TestCodeAsync(
            """
            using System.Collections.Generic;

            namespace Example;

            public class Program
            {
                public void Process(Dictionary<string, int> dictionary, string key)
                {
                    if (!dictionary.ContainsKey(key))
                    {
                        [|dictionary.Add(key, 1)|];
                    }

                    if (dictionary.ContainsKey(key))
                    {
                        [|dictionary.Remove(key)|];
                    }
                }
            }
            """);
    }
}

