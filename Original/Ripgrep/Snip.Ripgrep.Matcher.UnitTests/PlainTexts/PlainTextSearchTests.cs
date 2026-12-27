using System.Collections;

namespace Snip.Ripgrep.Matcher.PlainTexts;

[TestClass]
public sealed class PlainTextSearchTests
{
    /// <summary>Texts that no searched text holds. With them a list is long enough to be searched for without an expression.</summary>
    private static readonly string[] Padding = [.. Enumerable.Range(0, PlainTextSearch.FewestTexts).Select(number => $"#{number}#")];

    private const int ManyCharacters = 1_000_000;

    public TestContext TestContext { get; set; } = null!;

    // The expected matches were measured with the pinned rg 16.0.0 (rg -F -o -b), with the padding in the list too.
    [TestMethod]
    [DataRow("ab|abcd|abc", "abcd abc", "0:ab,5:ab")]
    [DataRow("abcd|ab|abc", "abcd abc", "0:abcd,5:ab")]
    [DataRow("abc|ab|abc|ab", "abcab", "0:abc,3:ab")]
    [DataRow("bc|abcd", "abcabcd", "1:bc,3:abcd")]
    [DataRow("aa", "aaaaa", "0:aa,2:aa")]
    [DataRow("a.c|b", "abc a.c", "1:b,4:a.c")]
    public void FindMatches_LongListOfPlainTexts_GivesTheFirstInTheListNotTheLongest(string texts, string line, string expected)
    {
        MatcherOptions options = new() { Patterns = [.. texts.Split('|'), .. Padding], FixedStrings = true };

        string matches = Describe(RipgrepMatcher.Build(options), line);

        Assert.IsTrue(PlainTextSearch.CanSearchFor(options));
        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow(CaseMode.Sensitive, false)]
    [DataRow(CaseMode.Insensitive, false)]
    [DataRow(CaseMode.Smart, false)]
    [DataRow(CaseMode.Sensitive, true)]
    public void FindMatches_RandomTextsThatStartWithOneAnother_AreThoseOfTheSingleExpression(CaseMode mode, bool inverts)
    {
        // The same texts every time.
        Random random = new(844);
        for (int round = 0; round < 300; round++)
        {
            string[] texts = [.. Enumerable.Range(0, random.Next(1, 8)).Select(_ => RandomText(random, random.Next(0, 5)))];
            MatcherOptions few = new() { Patterns = texts, FixedStrings = true, Case = mode, InvertMatch = inverts };
            RipgrepMatcher expression = RipgrepMatcher.Build(few);
            RipgrepMatcher plain = RipgrepMatcher.Build(few with { Patterns = [.. texts, .. Padding] });
            for (int line = 0; line < 10; line++)
            {
                string text = RandomText(random, random.Next(0, 15));
                string shown = $"[{string.Join('|', texts)}] in [{text}]";

                Assert.AreEqual(Describe(expression, text), Describe(plain, text), shown);
                Assert.AreEqual(expression.SelectsLine(text), plain.SelectsLine(text), shown);
                Assert.AreEqual(expression.FindFirstInRest(text, 0), plain.FindFirstInRest(text, 0), shown);
            }
        }
    }

    [TestMethod]
    [DataRow(true, false)]
    [DataRow(false, true)]
    public void FindMatches_WholeWordsOrLines_AreThoseOfTheSingleExpression(bool words, bool lines)
    {
        MatcherOptions few = new() { Patterns = ["ab", "abc", "", "c"], FixedStrings = true, WordRegexp = words, LineRegexp = lines };
        MatcherOptions many = few with { Patterns = [.. few.Patterns, .. Padding] };
        foreach (string line in (string[])["abc", "ab", "c ab-abc", "abcd", ""])
        {
            Assert.AreEqual(Describe(RipgrepMatcher.Build(few), line), Describe(RipgrepMatcher.Build(many), line), line);
        }
    }

    [TestMethod]
    public void FindMatches_InvalidBytes_AreMatchedByNoText()
    {
        MatcherOptions options = new() { Patterns = ["b", .. Padding], FixedStrings = true };

        IReadOnlyList<MatchSpan> matches = RipgrepMatcher.Build(options).FindMatches(SearchedText.Decode([(byte)'a', 0xFF, (byte)'b']));

        CollectionAssert.AreEqual(new MatchSpan[] { new(2, 1) }, matches.ToArray());
    }

    [TestMethod]
    [DataRow("0", true)]
    [DataRow("00", true)]
    [DataRow("1", false)]
    [DataRow("name", false)]
    public void FindGroup_MatchOfAPlainText_HasOnlyTheWholeMatch(string name, bool isThere)
    {
        PlainTextSearch search = new(["bc"], ignoresCase: false, CancellationToken.None);

        MatchSpan? group = search.FindInRest("abc", 0)!.FindGroup(name);

        Assert.AreEqual(isThere ? new MatchSpan(1, 2) : null, group);
    }

    [TestMethod]
    [DataRow("a", true, true)]
    [DataRow("a.b", true, true)]
    [DataRow("a.b", false, false)]
    [DataRow("a", false, true)]
    [DataRow("\U0001F600", true, true)]
    [DataRow("a\nb", true, false)]
    [DataRow("a\r", true, false)]
    [DataRow("\0", true, false)]
    [DataRow("\uFFFF", true, false)]
    public void CanSearchFor_OneTextAmongMany_TakesOnlyPlainOnes(string text, bool isFixed, bool expected)
    {
        MatcherOptions options = new() { Patterns = [.. Enumerable.Repeat("x", PlainTextSearch.FewestTexts), text], FixedStrings = isFixed };

        Assert.AreEqual(expected, PlainTextSearch.CanSearchFor(options));
    }

    [TestMethod]
    public void CanSearchFor_HalfACharacterAlone_IsLeftToTheExpression()
    {
        MatcherOptions options = new() { Patterns = [.. Padding, "a\uD83D"], FixedStrings = true };

        Assert.IsFalse(PlainTextSearch.CanSearchFor(options));
    }

    [TestMethod]
    public void CanSearchFor_ShortListOrOtherOptions_IsLeftToTheExpression()
    {
        MatcherOptions options = new() { Patterns = Padding, FixedStrings = true };

        Assert.IsTrue(PlainTextSearch.CanSearchFor(options));
        Assert.IsFalse(PlainTextSearch.CanSearchFor(options with { Patterns = Padding[1..] }));
        Assert.IsFalse(PlainTextSearch.CanSearchFor(options with { Pcre2 = true }));
        Assert.IsFalse(PlainTextSearch.CanSearchFor(options with { NoUnicode = true }));
        Assert.IsFalse(PlainTextSearch.CanSearchFor(options, mostCharacters: 10));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Build_LongListUnderCrlf_SeesCarriageReturnsOnlyAcrossLines(bool multiline)
    {
        MatcherOptions options = new() { Patterns = Padding, FixedStrings = true, Multiline = multiline, LineTerminator = LineTerminator.CarriageReturnLineFeed };

        RipgrepMatcher matcher = RipgrepMatcher.Build(options);

        Assert.AreEqual(multiline, matcher.MayMatchCarriageReturn);
        Assert.IsFalse(matcher.SearchesAcrossLines);
        Assert.IsFalse(matcher.TestsLinesOneByOne);
    }

    [TestMethod]
    public void Constructor_VeryManyTexts_FindsTheLastOfThem()
    {
        string[] texts = [.. Enumerable.Range(0, PlainTextSearch.ManyTexts).Select(number => $"#{number}#")];

        CapturedMatch? match = Search(texts).FindInRest($"a{texts[^1]}", 0);

        Assert.AreEqual(new MatchSpan(1, texts[^1].Length), match!.Span);
    }

    // Time that grows with the square of these sizes would be hours.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void FindMatches_VeryLongTextOfOneLetterInTheSameLetter_TakesLinearTime()
    {
        string[] texts = [new('a', ManyCharacters)];

        IEnumerable<CapturedMatch> matches = Search(texts).FindEach(new string('a', (2 * ManyCharacters) + 1), 0);

        CollectionAssert.AreEqual(new MatchSpan[] { new(0, ManyCharacters), new(ManyCharacters, ManyCharacters) }, matches.Select(match => match.Span).ToArray());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void FindMatches_LongTextsThatNearlyMatchEverywhere_TakesLinearTime()
    {
        string letters = new('a', ManyCharacters);

        int matches = Search([letters + "b", "b" + letters, "a"]).FindEach(letters, 0).Count();

        Assert.AreEqual(ManyCharacters, matches);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void FindMatches_ManyTextsSharingLongStartsAndEnds_TakesLinearTime()
    {
        string letters = new('a', 1000);
        string[] texts = [.. Enumerable.Range(0, 1000).SelectMany(number => (string[])[$"{letters}{number}b", $"b{number}{letters}"])];

        int matches = Search(texts).FindEach(new string('a', ManyCharacters), 0).Count();

        Assert.AreEqual(0, matches);
    }

    [TestMethod]
    public void Constructor_CancelledWhileBuilding_StopsSoon()
    {
        using CancellationTokenSource source = new();
        CancellingList texts = new([new string('a', ManyCharacters)], source, cancelAt: 10_000);

        Assert.ThrowsExactly<OperationCanceledException>(() => new PlainTextSearch(texts, ignoresCase: false, source.Token));

        Assert.IsLessThan(50_000, texts.Reads);
    }

    [TestMethod]
    public void FindEach_CancelledWhileSearching_StopsSoon()
    {
        using CancellationTokenSource source = new();
        CancellingList texts = new(["a"], source, cancelAt: 100);
        PlainTextSearch search = new(texts, ignoresCase: false, source.Token);

        Assert.ThrowsExactly<OperationCanceledException>(() => search.FindEach(new string('a', ManyCharacters), 0).Count());

        Assert.IsLessThan(100_000, texts.Reads);
    }

    [TestMethod]
    public void SelectsLine_CancelledAfterBuilding_Throws()
    {
        using CancellationTokenSource source = new();
        RipgrepMatcher matcher = RipgrepMatcher.Build(new() { Patterns = Padding, FixedStrings = true, Cancellation = source.Token });
        source.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => matcher.SelectsLine("a"));
    }

    private PlainTextSearch Search(IReadOnlyList<string> texts) => new(texts, ignoresCase: false, TestContext.CancellationToken);

    private static string Describe(RipgrepMatcher matcher, string text) =>
        string.Join(",", matcher.FindMatches(text).Select(match => $"{match.Index}:{text.Substring(match.Index, match.Length)}"));

    /// <summary>A text of few different characters, among them letters with several forms and some past U+FFFF.</summary>
    private static string RandomText(Random random, int length) =>
        string.Concat(Enumerable.Range(0, length).Select(_ => random.GetItems(["a", "a", "b", "b", "A", "s", "\u017F", "K", "\u212A", "\U00010400", "\U00010428", "\U0001F600"], 1)[0]));

    /// <summary>A list that cancels a source once its texts have been read so many times.</summary>
    private sealed class CancellingList(string[] texts, CancellationTokenSource source, int cancelAt) : IReadOnlyList<string>
    {
        public int Reads { get; private set; }

        public int Count => texts.Length;

        public string this[int index]
        {
            get
            {
                if (++Reads == cancelAt)
                {
                    source.Cancel();
                }

                return texts[index];
            }
        }

        public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)texts).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
