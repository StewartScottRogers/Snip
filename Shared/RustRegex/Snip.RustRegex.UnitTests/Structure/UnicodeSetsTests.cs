namespace Snip.RustRegex.Structure;

[TestClass]
public sealed class UnicodeSetsTests
{
    [TestMethod]
    [DataRow('w', 'a', true)]
    [DataRow('w', 0xE9, true)]
    [DataRow('w', 0x200D, true)]
    [DataRow('w', '-', false)]
    [DataRow('W', '-', true)]
    [DataRow('W', 'a', false)]
    [DataRow('d', 0x661, true)]
    [DataRow('D', 0x661, false)]
    [DataRow('s', 0x3000, true)]
    [DataRow('S', '\n', false)]
    [DataRow('S', 0x10FFFF, true)]
    public void Perl_Unicode_HoldsWhatTheClassMatches(char letter, int codePoint, bool expected) =>
        Assert.AreEqual(expected, UnicodeSets.Perl(letter, isUnicode: true).Contains(codePoint));

    [TestMethod]
    [DataRow('w', "[30-39 41-5A 5F 61-7A]")]
    [DataRow('d', "[30-39]")]
    [DataRow('D', "[0-2F 3A-FF]")]
    [DataRow('s', "[9-D 20]")]
    [DataRow('S', "[0-8 E-1F 21-FF]")]
    public void Perl_NotUnicode_HoldsBytes(char letter, string expected) => Assert.AreEqual(expected, NodeText.Of(UnicodeSets.Perl(letter, isUnicode: false)));

    [TestMethod]
    [DataRow("Lu", 'A', true)]
    [DataRow("Lu", 'a', false)]
    [DataRow("L", 'a', true)]
    [DataRow("Co", 0xF0000, true)]
    [DataRow("Cn", 0x50000, true)]
    [DataRow("Cn", 0xFFFFE, true)]
    [DataRow("Cn", 0x10FFFF, true)]
    [DataRow("Cn", 0x10FFFD, false)]
    [DataRow("Cf", 0xE0001, true)]
    [DataRow("Greek", 'a', true)]
    [DataRow("", 'a', true)]
    public void Property_Name_HoldsTheCategoryOrElseTheLetters(string name, int codePoint, bool expected)
    {
        Assert.AreEqual(expected, UnicodeSets.Property(name, isNegated: false).Contains(codePoint));
        Assert.AreEqual(!expected, UnicodeSets.Property(name, isNegated: true).Contains(codePoint));
    }

    [TestMethod]
    [DataRow('a', true, "[41 61]")]
    [DataRow('s', true, "[53 73 17F]")]
    [DataRow('K', true, "[4B 6B 212A]")]
    [DataRow(0xE5, true, "[C5 E5 212B]")]
    [DataRow('s', false, "[53 73]")]
    [DataRow(0xE5, false, "[E5]")]
    [DataRow(0xD800, true, "[D800]")]
    [DataRow('1', true, "[31]")]
    public void Fold_OneCharacter_AddsItsOtherCases(int codePoint, bool isUnicode, string expected) =>
        Assert.AreEqual(expected, NodeText.Of(UnicodeSets.Fold(CharacterSet.Of((codePoint, codePoint)), isUnicode)));

    [TestMethod]
    public void Fold_LargeSet_StaysAsItIs()
    {
        CharacterSet set = CharacterSet.Of((0x4E00, 0x9FFF));

        Assert.AreSame(set, UnicodeSets.Fold(set, isUnicode: true));
    }
}
