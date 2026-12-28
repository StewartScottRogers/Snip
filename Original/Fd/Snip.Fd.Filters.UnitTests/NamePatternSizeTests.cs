using System.Diagnostics;
using Snip.RustRegex;

namespace Snip.Fd.Filters;

// The sizes were measured with the pinned fd 10.5.2 on Windows, by the largest count it takes.
[TestClass]
public sealed class NamePatternSizeTests
{
    [TestMethod]
    [DataRow("\\w{215}", CaseMode.Smart)]
    [DataRow("\\w{500}{5}", CaseMode.Smart)]
    [DataRow("a{131100}", CaseMode.Insensitive)]
    [DataRow("a{327700}", CaseMode.Sensitive)]
    [DataRow("(a){327700}", CaseMode.Sensitive)]
    [DataRow("[a-z]{145700}", CaseMode.Sensitive)]
    [DataRow(".{10900}", CaseMode.Insensitive)]
    public void Create_APatternPastTheSizeLimit_IsRefused(string pattern, CaseMode caseMode)
    {
        RegexSizeException exception = Assert.ThrowsExactly<RegexSizeException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, caseMode));

        Assert.AreEqual("Compiled regex exceeds size limit of 10485760 bytes.", exception.Message);
    }

    [TestMethod]
    [DataRow("\\w{190}", CaseMode.Smart)]
    [DataRow("a{131000}", CaseMode.Insensitive)]
    [DataRow("a{327600}", CaseMode.Sensitive)]
    [DataRow("(a){327600}", CaseMode.Sensitive)]
    [DataRow("((a)){327600}", CaseMode.Sensitive)]
    public void Create_APatternWithinTheSizeLimit_IsTaken(string pattern, CaseMode caseMode) =>
        Assert.IsNotNull(NamePattern.Create(pattern, PatternSyntax.Regex, caseMode));

    [TestMethod]
    [DataRow(PatternSyntax.FixedString)]
    [DataRow(PatternSyntax.Exact)]
    public void Create_ATextTooLargeToCompileWithoutCase_IsRefused(PatternSyntax syntax) =>
        Assert.ThrowsExactly<RegexSizeException>(() => NamePattern.Create(new string('a', 200_000), syntax, CaseMode.Insensitive));

    // Each is refused in well under a second on an idle machine. The bound is far above that because the fast tests of every
    // project run side by side, and tells a refusal from the work of building what the pattern describes: 1,000,000,000 letters.
    [TestMethod]
    [DoNotParallelize]
    [Timeout(60_000)]
    public void Create_HostilePatterns_AreRefusedWithinThirtySeconds()
    {
        string nested = new string('(', 100_000) + "a" + new string(')', 100_000);
        // The plain forms of the two refusals: a repetition past the size limit, and groups past the nesting limit.
        Assert.ThrowsExactly<RegexSizeException>(() => NamePattern.Create("a{4000000}", PatternSyntax.Regex, CaseMode.Smart));
        Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create(new string('(', 251) + new string(')', 251), PatternSyntax.Regex, CaseMode.Smart));

        AssertRefusedWithinThirtySeconds<RegexSizeException>("((a{1000}){1000}){1000}");
        AssertRefusedWithinThirtySeconds<RegexSyntaxException>(nested);

        static void AssertRefusedWithinThirtySeconds<TRefusal>(string pattern)
            where TRefusal : FormatException
        {
            Stopwatch watch = Stopwatch.StartNew();
            Assert.ThrowsExactly<TRefusal>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));
            Assert.IsLessThan(TimeSpan.FromSeconds(30), watch.Elapsed);
        }
    }

    // fd reads the pattern's parts, not the compiled pattern, to see that only hidden names match it.
    [TestMethod]
    public void IsOne_APatternTooLargeThatStartsWithADot_IsStillSeen() =>
        Assert.IsTrue(LeadingDotPattern.IsOne("^\\.\\w{215}", PatternSyntax.Regex));
}
