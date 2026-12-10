// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Tests.Assertions;
using Fixalis.Tests.Utilities;

namespace Fixalis.Tests.Core.Testing;

public class MarkupParsingHelpersTests
{
    [Test]
    public async Task SplitNoCaretSource()
    {
        var split = MarkupParsingHelpers.SplitMultiCaretMarkupToSingleCarets(
            """
            abcde
            """);

        IEnumerable<string> expected = [];
        await Assert.That(split).SequenceEquals(expected);
    }

    [Test]
    public async Task SplitSingleCaretSource()
    {
        var split = MarkupParsingHelpers.SplitMultiCaretMarkupToSingleCarets(
            """
            abc$$de
            """);
        IEnumerable<string> expected = ["abc$$de"];
        await Assert.That(split).SequenceEquals(expected);
    }

    [Test]
    public async Task SplitMultiCaretSource()
    {
        var split = MarkupParsingHelpers.SplitMultiCaretMarkupToSingleCarets(
            """
            $$a$$b$$c$$d$$e$$
            """);
        IEnumerable<string> expected = [
            "$$abcde",
            "a$$bcde",
            "ab$$cde",
            "abc$$de",
            "abcd$$e",
            "abcde$$",
        ];
        await Assert.That(split).SequenceEquals(expected);
    }
}

