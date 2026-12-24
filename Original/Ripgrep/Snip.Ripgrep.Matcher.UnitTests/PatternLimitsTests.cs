namespace Snip.Ripgrep.Matcher;

/// <summary>Pins which patterns rg 16.0.0 refuses although their syntax is valid. Every case was measured with it.</summary>
[TestClass]
public sealed class PatternLimitsTests
{
    private const string NulRefusal =
        "rg: pattern contains \"\\0\" but it is impossible to match\n\n"
        + "Consider enabling text mode with the --text flag (or -a for short). Otherwise,\n"
        + "binary detection is enabled and matching a NUL byte is impossible.\n";

    [TestMethod]
    [DataRow("a\\x00")]
    [DataRow("\\x00")]
    [DataRow("a\0b.")]
    [DataRow("(a)|\\x00")]
    [DataRow("a|\\x00|bc")]
    [DataRow("[ab]|\\x00")]
    [DataRow("ax|a\\x00")]
    [DataRow("abc|d\\x00")]
    [DataRow("a\\x00?")]
    [DataRow("|\\x00")]
    [DataRow("[^\\x01-\\x{10ffff}]")]
    [DataRow("(?:\\x00{2}){0,1}")]
    [DataRow("(?-u)\\x00")]
    [DataRow("a\\x00|\\n")]
    [DataRow("(?:a\\x00){4000000000}")]
    public void Build_PatternThatNamesANul_IsRefused(string pattern) => Assert.AreEqual(NulRefusal, Refusal(Options(pattern) with { RefusesNul = true }));

    [TestMethod]
    [DataRow("a|\\x00")]
    [DataRow("(?:a)|(?:\\x00)")]
    [DataRow("(?:a|\\x00)b")]
    [DataRow("[\\x00]|a")]
    [DataRow("[\\x00a]")]
    [DataRow("[\\x00-\\x01]")]
    [DataRow("\\x00{0}")]
    [DataRow("(?:b\\x00){0}")]
    [DataRow("\\w[a]|\\w\\x00")]
    [DataRow("[^\\s\\S]")]
    public void Build_NulIsOneChoiceOfAClassOrLeftOut_IsTaken(string pattern) => Assert.IsNull(Refusal(Options(pattern) with { RefusesNul = true }));

    [TestMethod]
    public void Build_NulWhereFilesAreText_IsTaken() => Assert.IsNull(Refusal(Options("a\\x00")));

    [TestMethod]
    [DataRow(CaseMode.Sensitive, false, "a\0b", false)]
    [DataRow(CaseMode.Sensitive, true, "a.\0b", false)]
    [DataRow(CaseMode.Sensitive, false, "a.\0b", true)]
    [DataRow(CaseMode.Insensitive, true, "a\0b", true)]
    [DataRow(CaseMode.Smart, false, "a\0b", true)]
    public void Build_NulInAPlainText_IsRefusedOnlyWhenThePatternIsNoText(CaseMode mode, bool fixedStrings, string pattern, bool isRefused) =>
        Assert.AreEqual(isRefused ? NulRefusal : null, Refusal(Options(pattern) with { RefusesNul = true, Case = mode, FixedStrings = fixedStrings }));

    [TestMethod]
    public void Build_NulWithPcre2_IsTaken() => Assert.IsNull(Refusal(Options("a\\x00") with { RefusesNul = true, Pcre2 = true }));

    [TestMethod]
    [DataRow("\\w{500}{5}")]
    [DataRow("((a{1000}){1000}){1000}")]
    [DataRow("a{4000000000}")]
    [DataRow("(?s).{200000}")]
    public void Build_PatternOverTheUsualLimit_IsRefusedWithoutBeingCompiled(string pattern) =>
        Assert.AreEqual("rg: compiled regex exceeds size limit of 104857600\n", Refusal(Options(pattern)));

    [TestMethod]
    [DataRow("a\\w", 1000UL, true)]
    [DataRow("a\\w", 100_000UL, false)]
    [DataRow("abc", 0UL, false)]
    [DataRow("abc$", 0UL, true)]
    public void Build_RegexSizeLimit_DecidesWhatIsTooLarge(string pattern, ulong limit, bool isRefused) =>
        Assert.AreEqual(isRefused ? $"rg: compiled regex exceeds size limit of {limit}\n" : null, Refusal(Options(pattern) with { RegexSizeLimit = limit }));

    [TestMethod]
    [DataRow(false, false, false)]
    [DataRow(true, false, true)]
    [DataRow(false, true, true)]
    public void Build_WordOrLineRegexp_AddsToTheSize(bool word, bool line, bool isRefused) =>
        Assert.AreEqual(isRefused, Refusal(Options("abc") with { RegexSizeLimit = 0, WordRegexp = word, LineRegexp = line }) is not null);

    [TestMethod]
    public void Build_SizeLimitWithPcre2_HasNoSay() => Assert.IsNull(Refusal(Options("\\w+") with { RegexSizeLimit = 0, Pcre2 = true }));

    [TestMethod]
    public void Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed() =>
        Assert.IsNotNull(Refusal(Options(".$") with { Multiline = true, MultilineDotAll = true, RegexSizeLimit = 100 }));

    [TestMethod]
    [DataRow("(", ")")]
    [DataRow("[", "]")]
    public void Build_PartsInMoreThan250Others_AreRefusedAsRipgrepDoes(string open, string close)
    {
        string pattern = string.Concat(Enumerable.Repeat(open, 300)) + "a" + string.Concat(Enumerable.Repeat(close, 300));

        string? refusal = Refusal(Options(pattern));

        Assert.AreEqual(
            $"rg: regex parse error:\n    (?:{pattern})\n    {new string(' ', 252)}{new string('^', 103)}\nerror: exceed the maximum number of nested parentheses/brackets (250)\n",
            refusal);
    }

    [TestMethod]
    public void Build_ClassesOfVeryManyRanges_AreRefusedWhateverTheLimitIs()
    {
        string pattern = string.Concat(Enumerable.Range(0x4E00, 8000).Select(code => $"[\\w\\W\\pL\\PL{(char)code}a[\\w]]"));

        Assert.IsNotNull(Refusal(Options(pattern) with { RegexSizeLimit = ulong.MaxValue }));
    }

    [TestMethod]
    public void Build_ManyRepeatedRepetitions_AreRefused() =>
        StringAssert.EndsWith(Refusal(Options("a" + new string('*', 100_000))), "error: exceed the maximum number of nested parentheses/brackets (250)\n");

    private static MatcherOptions Options(string pattern) => new() { Patterns = [pattern] };

    private static string? Refusal(MatcherOptions options)
    {
        try
        {
            _ = RipgrepMatcher.Build(options);
            return null;
        }
        catch (RipgrepPatternException refused)
        {
            return refused.ErrorText;
        }
    }
}
