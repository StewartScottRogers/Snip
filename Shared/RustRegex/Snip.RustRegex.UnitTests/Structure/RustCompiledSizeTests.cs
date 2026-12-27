namespace Snip.RustRegex.Structure;

[TestClass]
public sealed class RustCompiledSizeTests
{
    private static readonly RustSyntaxFlags Flags = new(IgnoresCase: false, IsMultiline: true, IsDotAll: false, IsExtended: false, IsUnicode: true);

    // Each is the smallest --regex-size-limit with which rg 16.0.0 takes the pattern.
    [TestMethod]
    [DataRow("", 240)]
    [DataRow("a$", 272)]
    [DataRow("[^\\s\\S]$", 304)]
    [DataRow("ab$", 304)]
    [DataRow("abc$", 336)]
    [DataRow("abcdefghij$", 560)]
    [DataRow("(a)$", 336)]
    [DataRow("(ab)$", 368)]
    [DataRow("(?P<nm>a)$", 336)]
    [DataRow("^a$", 304)]
    [DataRow("\\ba", 272)]
    [DataRow("\\b\\b\\ba", 336)]
    [DataRow("a*", 280)]
    [DataRow("a+", 280)]
    [DataRow("a?", 312)]
    [DataRow("a*?", 280)]
    [DataRow("a{5}$", 400)]
    [DataRow("a{10}$", 560)]
    [DataRow("a{0,5}$", 664)]
    [DataRow("a{0,10}$", 1024)]
    [DataRow("a{5,}$", 440)]
    [DataRow("a{5,10}$", 792)]
    [DataRow("a|b$", 376)]
    [DataRow("ab|cd$", 440)]
    [DataRow("ab|cd|ef$", 508)]
    [DataRow("ab|cd|ef|gh$", 576)]
    [DataRow("(?:ab|cd|ef|gh|ij)$", 720)]
    [DataRow("[ab]$", 312)]
    [DataRow("[a-z]$", 312)]
    [DataRow("[a-z0-9]$", 320)]
    [DataRow("[a-z0-9_]$", 328)]
    [DataRow("[acegikmoqsuwy]$", 408)]
    [DataRow(".$", 1176)]
    [DataRow(".*$", 1216)]
    [DataRow("(?s).$", 1176)]
    [DataRow("\\d$", 5292)]
    [DataRow("\\s$", 892)]
    [DataRow("\\S$", 2100)]
    [DataRow("[^a]$", 1212)]
    [DataRow("[^a][^a]$", 2248)]
    [DataRow("(?-u)\\w$", 336)]
    [DataRow("(?i)a$", 320)]
    [DataRow("(?i)k$", 412)]
    [DataRow("(?i)abc$", 480)]
    [DataRow("é$", 304)]
    [DataRow("[é-ü]$", 352)]
    [DataRow("(?-u:\\b)a", 272)]
    [DataRow(".", 1144)]
    [DataRow("[a-z]", 280)]
    [DataRow("(a|b)c", 376)]
    [DataRow("(?:)", 240)]
    [DataRow("()", 304)]
    [DataRow("^", 240)]
    [DataRow("$", 240)]
    [DataRow("(?i)abcdef$", 720)]
    [DataRow("(?:abc|abd|abe)$", 708)]
    [DataRow("(?:abc|ab|a)$", 504)]
    [DataRow("a|b|c$", 412)]
    [DataRow("(?:a|b|c)$", 312)]
    [DataRow("(?:foo1|foo2)\\b", 700)]
    [DataRow("(?:a|bc)$", 424)]
    [DataRow("(?:a|b|cd)$", 432)]
    [DataRow("(?:ax|ay)$", 428)]
    [DataRow("(?:ax|ay|bz)$", 508)]
    [DataRow("(?:a|\\d)$", 5396)]
    [DataRow("[ab]|c$", 416)]
    [DataRow("(?:[ab]|c)$", 416)]
    [DataRow("(?:[ab]|[cd])$", 312)]
    [DataRow("(?:é|è|ab)$", 508)]
    [DataRow("[^\\s]$", 2100)]
    [DataRow("a{0}$", 240)]
    [DataRow("a{1}$", 272)]
    [DataRow("a{0,1}$", 344)]
    [DataRow("a{1,1}$", 272)]
    [DataRow("(?:a*)*$", 424)]
    [DataRow("(?:a{2}){3}$", 432)]
    [DataRow("(?:){5}$", 240)]
    [DataRow("\\b{5}a$", 304)]
    [DataRow("(?:^){5}a$", 304)]
    [DataRow("(?:a|){3}$", 648)]
    [DataRow("(a){3}$", 528)]
    [DataRow("\\x{10000}$", 368)]
    [DataRow("[\\x{10000}-\\x{10FFFF}]$", 636)]
    [DataRow("\\x{1F600}|a$", 472)]
    [DataRow("(?s)[\\x00-\\x{10FFFF}]$", 1176)]
    [DataRow("[[:alpha:]]$", 320)]
    [DataRow("[[:^alpha:]]$", 1248)]
    [DataRow("(?m)a$", 272)]
    [DataRow("a(?i)b$", 352)]
    [DataRow("(?:a(?i)b|c)$", 504)]
    [DataRow("(?:ab)*$", 344)]
    [DataRow("(?:ab)+$", 344)]
    [DataRow("(?:ab)?$", 376)]
    [DataRow("(?:ab|)$", 408)]
    [DataRow("(?:|ab)$", 408)]
    [DataRow("(?:|)$", 376)]
    [DataRow("(?:ab||cd)$", 476)]
    [DataRow("\\bfoo\\b", 368)]
    [DataRow("\\b{start}a", 272)]
    [DataRow("\\<a\\>", 304)]
    [DataRow("a.*b", 1248)]
    [DataRow("(?:the|then|them|these)$", 1064)]
    [DataRow("(?:a|ab|abc)$", 504)]
    [DataRow("(?:ab|ab)$", 408)]
    [DataRow("(?:foo|bar|foobar)$", 836)]
    [DataRow("(?:one|two|three|four|five|six|seven|eight|nine|ten)$", 2144)]
    [DataRow("(?:\\d+a|\\d+b|\\s)$", 11344)]
    [DataRow("(?:\\ba|\\bb)", 312)]
    [DataRow("(?:é1|è2)$", 564)]
    [DataRow("(?:a|b|c|d)e$", 344)]
    [DataRow("a(?:b)c$", 336)]
    [DataRow("(?:ab)(?:cd)$", 368)]
    [DataRow("(?:a(?:bc|bd)|ae)$", 596)]
    [DataRow("(?:(?:ab|cd)|ef)$", 568)]
    [DataRow("(?:(?i)foo|bar)$", 792)]
    [DataRow("\\p{Nd}$", 5292)]
    [DataRow("[^\\x00-\\x7F]$", 1104)]
    [DataRow("[\\x{4e00}-\\x{9fff}]$", 440)]
    [DataRow("[\\x{400}-\\x{4ff}]+$", 392)]
    [DataRow("[^\"\\\\]$", 1248)]
    [DataRow("[^,]*$", 1252)]
    [DataRow("(?i)[a-zé]$", 584)]
    [DataRow("(?i)[k-s]$", 480)]
    [DataRow("(?-u)[^a]$", 328)]
    [DataRow("(?-u:\\W)$", 352)]
    [DataRow("(?-u:\\w+)$", 376)]
    [DataRow("^\\s*(public|private)\\s+class", 2712)]
    [DataRow("https?://[^\\s]+", 2436)]
    [DataRow("(?:){0,3}$", 344)]
    [DataRow("(?:a?){2}$", 448)]
    [DataRow("(?:a?){2,}$", 488)]
    [DataRow("(?:a?)+$", 384)]
    [DataRow("(?:^|a)*$", 488)]
    [DataRow("(?:a{0,2}){0,2}$", 800)]
    [DataRow("(?:\\b)?a", 344)]
    [DataRow("(?:\\d?a|\\d?b)$", 10688)]
    [DataRow("(?:\\d[ab]+x|\\d[ab]+y)$", 5652)]
    [DataRow("(?:\\d+a|\\d+b)$", 10624)]
    [DataRow("(?:\\d\\da|\\d\\db)$", 10480)]
    [DataRow("(?:^\\da|^\\db)$", 5396)]
    [DataRow("(?:\\d\\d|\\da)$", 10512)]
    [DataRow("(?:\\d|\\da)$", 10512)]
    public void Exceeds_MeasuredPattern_IsRefusedJustBelowItsSize(string pattern, long size)
    {
        RustNode root = RustPattern.Read(pattern, Flags).Root;

        Assert.IsTrue(RustCompiledSize.Exceeds(root, (ulong)size - 1, "\n"));
        Assert.IsFalse(RustCompiledSize.Exceeds(root, (ulong)size, "\n"));
    }

    // rg 16.0.0 gives these sizes too, but the classes come from a newer or older Unicode table than .NET's.
    [TestMethod]
    [DataRow("\\w{3}$", 150004)]
    [DataRow("\\P{L}$", 43272)]
    [DataRow("\\S+@\\S+\\.\\w+$", 54300)]
    [DataRow("\\b(?:\\d{1,3}\\.){3}\\d{1,3}\\b", 62240)]
    [DataRow("\\w{0,3}$", 150284)]
    public void Exceeds_LargeClasses_IsWithinTwoPercent(string pattern, long size)
    {
        RustNode root = RustPattern.Read(pattern, Flags).Root;

        Assert.IsTrue(RustCompiledSize.Exceeds(root, (ulong)(size * 0.98), "\n"));
        Assert.IsFalse(RustCompiledSize.Exceeds(root, (ulong)(size * 1.02), "\n"));
    }

    [TestMethod]
    [DataRow("\\w{500}{5}", true)]
    [DataRow("((a{1000}){1000}){1000}", true)]
    [DataRow("a{4000000000}", true)]
    [DataRow("((a{100}){100}){100}", false)]
    [DataRow("\\w{2000}", false)]
    [DataRow("(\\w{20}){50}{2}", false)]
    [DataRow("a{3000000}", false)]
    [DataRow("(?:){4000000000}", false)]
    public void Exceeds_Ripgrep100MegabyteLimit_RefusesWhatRipgrepRefuses(string pattern, bool expected) =>
        Assert.AreEqual(expected, RustCompiledSize.Exceeds(RustPattern.Read(pattern, Flags).Root, 100 * 1024 * 1024, "\n"));

    // ripgrep looks for these texts by themselves, and then its limit has no say.
    [TestMethod]
    [DataRow("abc", false)]
    [DataRow("[ab]c", false)]
    [DataRow("a{10}", false)]
    [DataRow("(?:ab|cd)[xy]", false)]
    [DataRow("a{11}", true)]
    [DataRow("a{2,3}", true)]
    [DataRow("[a-k]", true)]
    [DataRow("[a-e][a-e]", true)]
    [DataRow("", true)]
    [DataRow("a$", true)]
    public void Exceeds_LimitZero_TakesFewShortTexts(string pattern, bool expected) =>
        Assert.AreEqual(expected, RustCompiledSize.Exceeds(RustPattern.Read(pattern, Flags).Root, 0, "\n"));

    [TestMethod]
    [DataRow(16, 5, false)]
    [DataRow(250, 5, false)]
    [DataRow(251, 5, true)]
    [DataRow(2999, 5, true)]
    [DataRow(3000, 5, false)]
    [DataRow(1, 100, false)]
    [DataRow(1, 101, true)]
    public void Exceeds_LimitZero_TakesFewOrVeryManyLiterals(int count, int length, bool expected)
    {
        IEnumerable<string> texts = Enumerable.Range(0, count).Select(number => number.ToString("D5", System.Globalization.CultureInfo.InvariantCulture).PadRight(length, 'x'));

        Assert.AreEqual(expected, RustCompiledSize.Exceeds(RustPattern.OfLiterals(texts).Root, 0, "\n"));
    }

    [TestMethod]
    public void Exceeds_PatternWithTooManyRangesToRead_IsPastAnyLimit()
    {
        RustPattern read = RustPattern.Read("a", Flags);

        Assert.IsFalse(RustCompiledSize.Exceeds(read, ulong.MaxValue, "\n", countsCaptures: true));
        Assert.IsTrue(RustCompiledSize.Exceeds(read with { HasTooManyRanges = true }, ulong.MaxValue, "\n", countsCaptures: true));
    }

    [TestMethod]
    public void Exceeds_CapturesNotCounted_TakeNothing()
    {
        RustNode root = RustPattern.Read("(a){11}", Flags).Root;
        RustNode bare = RustPattern.Read("a{11}", Flags).Root;
        ulong size = 208 + (11 * 32);

        Assert.IsTrue(RustCompiledSize.Exceeds(root, size, "\n"));
        Assert.IsFalse(RustCompiledSize.Exceeds(root, size, "\n", countsCaptures: false));
        Assert.IsFalse(RustCompiledSize.Exceeds(bare, size, "\n"));
        Assert.IsTrue(RustCompiledSize.Exceeds(root, size - 1, "\n", countsCaptures: false));
    }

    [TestMethod]
    public void Exceeds_CharactersThatEndALine_AreNotCounted()
    {
        RustNode root = RustPattern.Read("\\s$", Flags).Root;

        Assert.IsFalse(RustCompiledSize.Exceeds(root, 892, "\n"));
        Assert.IsTrue(RustCompiledSize.Exceeds(root, 855, string.Empty));
        Assert.IsFalse(RustCompiledSize.Exceeds(root, 856, string.Empty));
    }
}
