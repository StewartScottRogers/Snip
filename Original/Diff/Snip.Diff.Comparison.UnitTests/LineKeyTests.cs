using System.Text;

namespace Snip.Diff.Comparison;

[TestClass]
public sealed class LineKeyTests
{
    private static string Key(LineIgnore ignore, string line, bool utf8 = true) =>
        Encoding.UTF8.GetString(new LineKey(ignore, utf8).Of(Encoding.UTF8.GetBytes(line)).Span);

    [TestMethod]
    [DataRow(LineIgnore.None, "A \t\n", "A \t\n")]
    [DataRow(LineIgnore.Case, "Ab\u00c9\n", "ab\u00e9\n")]
    [DataRow(LineIgnore.AllSpace, " a\t\v\f\r b \n", "ab")]
    [DataRow(LineIgnore.SpaceChange, "  a \t b  \r\n", " a b")]
    [DataRow(LineIgnore.TrailingSpace, " a  b \t\n", " a  b")]
    [DataRow(LineIgnore.TrailingSpace, " \t\n", "")]
    [DataRow(LineIgnore.TrailingSpace, "", "")]
    [DataRow(LineIgnore.TabExpansion, "a\tb\n", "a       b\n")]
    [DataRow(LineIgnore.TabExpansion, "ab\r\tc", "ab\r        c")]
    [DataRow(LineIgnore.TabExpansion, "ab\b\tc", "ab\b       c")]
    [DataRow(LineIgnore.TabExpansion, "\b\tc", "\b        c")]
    [DataRow(LineIgnore.TabExpansion, "\U0001F600\tc", "\U0001F600       c")]
    [DataRow(LineIgnore.Case | LineIgnore.AllSpace, "A B\n", "ab")]
    public void AKey_LeavesOutWhatIsIgnored(LineIgnore ignore, string line, string expected) =>
        Assert.AreEqual(expected, Key(ignore, line));

    [TestMethod]
    [DataRow("a\u2003b", "ab")]
    [DataRow("a\u00a0b", "a\u00a0b")]
    [DataRow("a\u00e9b", "a\u00e9b")]
    [DataRow("a\u2007b", "a\u2007b")]
    [DataRow("a\u202fb", "a\u202fb")]
    [DataRow("a\u0085b", "a\u0085b")]
    public void InAUtf8Locale_SeparatorsThatBreakAreSpace(string line, string expected) =>
        Assert.AreEqual(expected, Key(LineIgnore.AllSpace, line));

    [TestMethod]
    public void OutsideUtf8_OnlyAsciiHasACaseAndIsSpace()
    {
        Assert.AreEqual("a\u00c9", Key(LineIgnore.Case, "A\u00c9", utf8: false));
        Assert.AreEqual("a\u2003b", Key(LineIgnore.AllSpace, "a\u2003b", utf8: false));
    }

    [TestMethod]
    public void LinesWithTheSameKey_AreNotChanged()
    {
        LineSet old = LineSet.Split("A\nb\n"u8.ToArray());
        LineSet @new = LineSet.Split("a\nc\n"u8.ToArray());

        IReadOnlyList<ChangedRun> runs = LineComparison.Compare(old, @new, 0, new LineKey(LineIgnore.Case, utf8: true), CancellationToken.None);

        Assert.AreEqual(new ChangedRun(1, 1, 1, 1), runs.Single());
    }
}
