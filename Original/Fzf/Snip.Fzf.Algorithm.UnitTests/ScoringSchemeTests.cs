namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class ScoringSchemeTests
{
    [TestMethod]
    [DataRow("default", 10, 9)]
    [DataRow("path", 8, 9)]
    [DataRow("history", 8, 8)]
    public void FromName_KnownScheme_HasFzfBoundaryBonuses(string name, int white, int delimiter)
    {
        ScoringScheme scheme = ScoringScheme.FromName(name)!;

        Assert.AreEqual((name, white, delimiter), (scheme.Name, scheme.BonusBoundaryWhite, scheme.BonusBoundaryDelimiter));
    }

    [TestMethod]
    public void FromName_UnknownScheme_ReturnsNull()
    {
        Assert.IsNull(ScoringScheme.FromName("bad"));
    }

    [TestMethod]
    public void Constants_MatchFzf()
    {
        Assert.AreEqual(
            (16, -3, -1, 8, 8, 7, 4, 2),
            (ScoringScheme.ScoreMatch, ScoringScheme.ScoreGapStart, ScoringScheme.ScoreGapExtension, ScoringScheme.BonusBoundary,
             ScoringScheme.BonusNonWord, ScoringScheme.BonusCamel123, ScoringScheme.BonusConsecutive, ScoringScheme.BonusFirstCharMultiplier));
    }

    [TestMethod]
    public void FromName_PathScheme_DelimitsOnSeparatorAndSlashOnly()
    {
        ScoringScheme windows = ScoringScheme.FromName("path", '\\')!;
        ScoringScheme unix = ScoringScheme.FromName("path", '/')!;

        Assert.AreEqual(CharClass.Delimiter, windows.ClassOf('\\'));
        Assert.AreEqual(CharClass.Delimiter, windows.ClassOf('/'));
        Assert.AreEqual(CharClass.NonWord, unix.ClassOf('\\'));
        Assert.AreEqual(CharClass.NonWord, unix.ClassOf(':'));
        Assert.AreEqual(CharClass.Delimiter, unix.InitialCharClass);
    }

    [TestMethod]
    [DataRow('a', (int)CharClass.Lower)]
    [DataRow('Z', (int)CharClass.Upper)]
    [DataRow('5', (int)CharClass.Number)]
    [DataRow(' ', (int)CharClass.White)]
    [DataRow('\t', (int)CharClass.White)]
    [DataRow(':', (int)CharClass.Delimiter)]
    [DataRow('.', (int)CharClass.NonWord)]
    [DataRow('é', (int)CharClass.Lower)]
    [DataRow('Ł', (int)CharClass.Upper)]
    [DataRow('٣', (int)CharClass.Number)]
    [DataRow('中', (int)CharClass.Letter)]
    [DataRow('\u2003', (int)CharClass.White)]
    [DataRow('©', (int)CharClass.NonWord)]
    public void ClassOf_Rune_ReturnsFzfClass(char rune, int expected)
    {
        Assert.AreEqual((CharClass)expected, ScoringScheme.FromName("default", '/')!.ClassOf(rune));
    }

    [TestMethod]
    [DataRow((int)CharClass.White, (int)CharClass.Lower, 10)]
    [DataRow((int)CharClass.Delimiter, (int)CharClass.Lower, 9)]
    [DataRow((int)CharClass.NonWord, (int)CharClass.Upper, 8)]
    [DataRow((int)CharClass.Lower, (int)CharClass.Upper, 7)]
    [DataRow((int)CharClass.Letter, (int)CharClass.Number, 7)]
    [DataRow((int)CharClass.Number, (int)CharClass.Number, 0)]
    [DataRow((int)CharClass.Lower, (int)CharClass.NonWord, 8)]
    [DataRow((int)CharClass.Lower, (int)CharClass.Delimiter, 8)]
    [DataRow((int)CharClass.Lower, (int)CharClass.White, 10)]
    [DataRow((int)CharClass.Upper, (int)CharClass.Lower, 0)]
    [DataRow((int)CharClass.Lower, (int)CharClass.Letter, 0)]
    public void Bonus_Transition_ReturnsFzfBonus(int previous, int current, int expected)
    {
        Assert.AreEqual(expected, ScoringScheme.FromName("default", '/')!.Bonus((CharClass)previous, (CharClass)current));
    }

    [TestMethod]
    public void BonusAt_FirstCharacter_IsWhiteBoundary()
    {
        ScoringScheme scheme = ScoringScheme.FromName("path", '/')!;

        Assert.AreEqual(8, scheme.BonusAt([(int)'a', (int)'/', (int)'b'], 0));
        Assert.AreEqual(9, scheme.BonusAt([(int)'a', (int)'/', (int)'b'], 2));
    }
}
