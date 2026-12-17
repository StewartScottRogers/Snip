namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class RuneFoldingTests
{
    [TestMethod]
    [DataRow('A', false, true, 'a')]
    [DataRow('A', true, true, 'A')]
    [DataRow('É', false, true, 'e')]
    [DataRow('É', false, false, 'é')]
    [DataRow('É', true, true, 'E')]
    [DataRow('.', false, true, '.')]
    public void FoldForScan_Rune_FoldsAsFzfScan(char rune, bool caseSensitive, bool normalize, char expected)
    {
        Assert.AreEqual(expected, RuneFolding.FoldForScan(rune, Settings(caseSensitive, normalize)));
    }

    [TestMethod]
    [DataRow('A', (int)CharClass.Upper, false, 'a')]
    [DataRow('A', (int)CharClass.Upper, true, 'A')]
    [DataRow('É', (int)CharClass.Upper, false, 'e')]
    [DataRow('é', (int)CharClass.Lower, true, 'e')]
    [DataRow('É', (int)CharClass.Upper, true, 'E')]
    public void FoldForMatrix_Rune_FoldsAsFzfV2(char rune, int charClass, bool caseSensitive, char expected)
    {
        Assert.AreEqual(expected, RuneFolding.FoldForMatrix(rune, (CharClass)charClass, Settings(caseSensitive, normalize: true)));
    }

    [TestMethod]
    public void FoldForMatrix_NormalisationOff_KeepsLatinLetter()
    {
        Assert.AreEqual('é', RuneFolding.FoldForMatrix('É', CharClass.Upper, Settings(caseSensitive: false, normalize: false)));
    }

    [TestMethod]
    [DataRow('É', false, true, 'e')]
    [DataRow('É', true, false, 'É')]
    public void FoldForAnchor_Rune_FoldsAsFzfPrefixAndSuffix(char rune, bool caseSensitive, bool normalize, char expected)
    {
        Assert.AreEqual(expected, RuneFolding.FoldForAnchor(rune, Settings(caseSensitive, normalize)));
    }

    private static MatchSettings Settings(bool caseSensitive, bool normalize) =>
        new(ScoringScheme.FromName("default", '/')!, caseSensitive, normalize, Forward: true, WithPositions: true);
}
