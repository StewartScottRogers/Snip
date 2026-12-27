namespace Snip.RustRegex.Structure;

[TestClass]
public sealed class RustPatternTests
{
    private static readonly RustSyntaxFlags Unicode = new() { IsUnicode = true };

    [TestMethod]
    [DataRow("a.b", "<'a' [0-9 B-10FFFF] 'b'>")]
    [DataRow("(?s).", "[0-10FFFF]")]
    [DataRow("(?s:.).", "<[0-10FFFF] [0-9 B-10FFFF]>")]
    [DataRow("(?-u).", "bytes[0-9 B-FF]")]
    [DataRow("(?s-u).", "bytes[0-FF]")]
    [DataRow("(?-u)[^a]", "bytes[0-60 62-FF]")]
    [DataRow("(?-u)\\w", "bytes[30-39 41-5A 5F 61-7A]")]
    [DataRow("^a$", "<^ 'a' $>")]
    [DataRow("(?m)^a$", "<^m 'a' $m>")]
    [DataRow("(?m:^)$", "<^m $>")]
    [DataRow("\\Aa\\z", "<\\A 'a' \\z>")]
    [DataRow("\\b{start}a\\B", "<\\b{start} 'a' \\B>")]
    [DataRow("\\<a\\>", "<\\< 'a' \\>>")]
    [DataRow("(?i)a1", "<[41 61] '1'>")]
    [DataRow("(?i)[a-b]", "[41-42 61-62]")]
    [DataRow("(?i)a(?-i)a", "<[41 61] 'a'>")]
    [DataRow("(?P<x>a)(?<y>b)", "<('a') ('b')>")]
    [DataRow("(?x) a b # c\n d", "'abd'")]
    [DataRow("(?x)a #", "'a'")]
    [DataRow("a+?b*", "<'a'{1,} 'b'{0,}>")]
    [DataRow("a?", "'a'{0,1}")]
    [DataRow("a{ 2 , 3 }", "'a'{2,3}")]
    [DataRow("a{99999999999}", "'a'{4294967295,4294967295}")]
    [DataRow("\\x41\\x{42}\\u0043", "'ABC'")]
    [DataRow("\\n\\.\\\\", "'\n.\\'")]
    [DataRow("\U0001F600", "'\U0001F600'")]
    [DataRow("[\U0001F600-\U0001F602]", "[1F600-1F602]")]
    public void Read_ValidPattern_GivesItsParts(string pattern, string expected)
    {
        RustPattern read = RustPattern.Read(pattern, Unicode);

        Assert.AreEqual(expected, NodeText.Of(read.Root));
        Assert.IsNull(read.TooDeep);
        Assert.IsFalse(read.HasTooManyRanges);
    }

    [TestMethod]
    [DataRow("[abc]", "[61-63]")]
    [DataRow("[^\\x00-\\x60]", "[61-10FFFF]")]
    [DataRow("[]a]", "[5D 61]")]
    [DataRow("[^]]", "[0-5C 5E-10FFFF]")]
    [DataRow("[a-]", "[2D 61]")]
    [DataRow("[a-c-]", "[2D 61-63]")]
    [DataRow("[a[bc]d]", "[61-64]")]
    [DataRow("[a[^\\x00-y]]", "[61 7A-10FFFF]")]
    [DataRow("[[:digit:]a]", "[30-39 61]")]
    [DataRow("[[:^ascii:]]", "[80-10FFFF]")]
    [DataRow("[[:foo:]]", "[3A 66 6F]")]
    [DataRow("[\\s\\S]", "[0-10FFFF]")]
    [DataRow("[^\\s\\S]", "[]")]
    [DataRow("[\\PL\\p{L}]", "[0-10FFFF]")]
    [DataRow("[\\t\\]]", "[9 5D]")]
    [DataRow("[a][a]", "'aa'")]
    [DataRow("[a](?i)[a]", "<'a' [41 61]>")]
    public void Read_Class_GivesItsRanges(string pattern, string expected) => Assert.AreEqual(expected, NodeText.Of(RustPattern.Read(pattern, Unicode).Root));

    // The translator refuses these; here they must only not fail.
    [TestMethod]
    [DataRow("a)b", "'ab'")]
    [DataRow("(a", "('a')")]
    [DataRow("*a", "'a'")]
    [DataRow("a{x", "'ax'")]
    [DataRow("[a", "'a'")]
    [DataRow("[", "[]")]
    [DataRow("a\\", "'a\\'")]
    [DataRow("[a\\", "[5C 61]")]
    [DataRow("[z-a]", "'z'")]
    [DataRow("[\\x{110000}]", "[30-31 78 7B 7D]")]
    [DataRow("\\xZ", "'xZ'")]
    [DataRow("\\x{110000}", "'x'{110000,110000}")]
    public void Read_InvalidPattern_PassesOverWhatIsWrong(string pattern, string expected) => Assert.AreEqual(expected, NodeText.Of(RustPattern.Read(pattern, Unicode).Root));

    [TestMethod]
    public void Read_HalfASurrogatePair_IsTheReplacementCharacter() => Assert.AreEqual("'\uFFFD'", NodeText.Of(RustPattern.Read("\uD83D", Unicode).Root));

    // The spans are those under the carets of rg 16.0.0, which puts a pattern in (?:).
    [TestMethod]
    [DataRow("(", 300, "a", ")", 252, 355)]
    [DataRow("(", 249, "a", ")", -1, 0)]
    [DataRow("(", 250, "a", ")", 252, 255)]
    [DataRow("", 0, "a", "", -1, 0)]
    [DataRow("[", 300, "a", "]", 252, 355)]
    [DataRow("[", 249, "a", "]", -1, 0)]
    [DataRow("[", 1000, "\\]a", "]", 252, 1757)]
    [DataRow("(", 1000, "a", ")", 252, 1755)]
    [DataRow("(?:", 260, "a", ")", 750, 795)]
    [DataRow("(a", 130, "", ")", 252, 268)]
    [DataRow("(a", 125, "", ")", -1, 0)]
    [DataRow("(a|", 130, "b", ")", 376, 399)]
    [DataRow("[a", 130, "", "]", 252, 268)]
    [DataRow("(?i)(", 130, "a", ")", 627, 660)]
    public void Read_NestedParts_FindsTheFirstThatIsTooDeep(string open, int times, string middle, string close, int start, int end)
    {
        string pattern = $"(?:{string.Concat(Enumerable.Repeat(open, times))}{middle}{string.Concat(Enumerable.Repeat(close, times))})";

        Range? tooDeep = RustPattern.Read(pattern, Unicode).TooDeep;

        Assert.AreEqual(start < 0 ? null : start..end, tooDeep);
    }

    [TestMethod]
    [DataRow(249, false)]
    [DataRow(250, true)]
    public void Read_RepeatedRepetitions_CountAsNested(int stars, bool isRefused) =>
        Assert.AreEqual(isRefused, RustPattern.Read($"(?:a{new string('*', stars)})", Unicode).TooDeep is not null);

    [TestMethod]
    public void Read_VeryDeepPattern_DoesNotOverflowTheStack()
    {
        Assert.IsNotNull(RustPattern.Read(new string('(', 200_000), Unicode).TooDeep);
        Assert.IsNotNull(RustPattern.Read(new string('[', 200_000), Unicode).TooDeep);
        Assert.IsNotNull(RustPattern.Read("a" + new string('*', 200_000), Unicode).TooDeep);
    }

    [TestMethod]
    public void Read_ClassesWithVeryManyRanges_StopsReading()
    {
        // Each class differs, so none is known from before.
        string pattern = string.Concat(Enumerable.Range(0x4E00, 8000).Select(code => $"[\\w\\W\\pL\\PL{(char)code}a[\\w]]"));

        Assert.IsTrue(RustPattern.Read(pattern, Unicode).HasTooManyRanges);
    }

    [TestMethod]
    public void RefuseNesting_Span_WordsItAsTheRegexCrate()
    {
        RegexSyntaxException refusal = RustPattern.RefuseNesting(3..5);

        Assert.AreEqual("exceed the maximum number of nested parentheses/brackets (250)", refusal.Message);
        Assert.AreEqual(3..5, refusal.Spans[0]);
    }

    // Each depth is the last that fd 10.5.2 accepts, which puts nothing around a pattern, and each span is that under its carets one level deeper.
    [TestMethod]
    [DataRow("(", "a", ")", 250, 250, 253)]
    [DataRow("(?:", "a", ")", 250, 750, 755)]
    [DataRow("(?i:", "a", ")", 250, 1000, 1006)]
    [DataRow("[", "a", "]", 250, 250, 253)]
    [DataRow("([", "a", "])", 125, 250, 255)]
    [DataRow("(a|", "b", ")", 125, 375, 380)]
    [DataRow("(", "ab", ")", 249, 250, 252)]
    [DataRow("(", "a*", ")", 249, 250, 252)]
    [DataRow("(", "\\w", ")", 250, 250, 254)]
    [DataRow("", "a", "*", 250, 0, 2)]
    public void FindNestingRefusal_PatternAtTheLimit_IsRefusedOneLevelDeeper(string open, string middle, string close, int accepted, int start, int end)
    {
        Assert.IsNull(RustPattern.FindNestingRefusal(Nest(open, middle, close, accepted)));

        RegexSyntaxException? refusal = RustPattern.FindNestingRefusal(Nest(open, middle, close, accepted + 1));

        Assert.AreEqual("exceed the maximum number of nested parentheses/brackets (250)", refusal?.Reason);
        Assert.AreEqual(start..end, refusal?.Spans[0]);
    }

    [TestMethod]
    [DataRow("(", ")", 1_000_000)]
    [DataRow("([", "])", 500_000)]
    public void FindNestingRefusal_AMillionLevels_IsRefused(string open, string close, int times) =>
        Assert.IsNotNull(RustPattern.FindNestingRefusal(Nest(open, "a", close, times)));

    // The regex crate looks at the depth only of a pattern whose groups are all closed.
    [TestMethod]
    [DataRow("", ")", "unopened group", 601)]
    [DataRow("", "))(", "unopened group", 601)]
    [DataRow("(", "", "unclosed group", 0)]
    [DataRow("(?x)", " # )", "exceed the maximum number of nested parentheses/brackets (250)", 253)]
    public void FindNestingRefusal_AnUnbalancedGroup_IsNamedFirst(string before, string after, string reason, int start)
    {
        RegexSyntaxException? refusal = RustPattern.FindNestingRefusal(before + Nest("(", "a", ")", 300) + after);

        Assert.AreEqual(reason, refusal?.Reason);
        Assert.AreEqual(start, refusal?.Spans[0].Start.Value);
    }

    [TestMethod]
    public void FindNestingRefusal_ManyPartsBesideOneAnother_IsNull() =>
        Assert.IsNull(RustPattern.FindNestingRefusal(string.Concat(Enumerable.Repeat("(a|[bc]+)*", 300))));

    private static string Nest(string open, string middle, string close, int times) =>
        string.Concat(Enumerable.Repeat(open, times)) + middle + string.Concat(Enumerable.Repeat(close, times));

    [TestMethod]
    public void OfLiterals_Texts_MatchesThemAsTheyAre()
    {
        Assert.AreEqual("<'a.b'|nothing>", NodeText.Of(RustPattern.OfLiterals(["a.b", string.Empty]).Root));
        Assert.AreEqual("'('", NodeText.Of(RustPattern.OfLiterals(["("]).Root));
    }
}
