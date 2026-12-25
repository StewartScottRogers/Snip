namespace Snip.Fzf.Query;

[TestClass]
public sealed class FzfUnicodeFormsTests
{
    [TestMethod]
    [DataRow("cafe", "cafe", true)]
    [DataRow("caf\u00e9", "caf\u00e9", true)]
    [DataRow("cafe\u0301", "caf\u00e9", true)]
    [DataRow("\u00e9e\u0301", "\u00e9e\u0301", false)]
    [DataRow("\u212b", "\u212b", false)]
    public void ToComposed_ComposesOnlyAComposedOrDecomposedText(string text, string expected, bool hasAlternative)
    {
        Assert.AreEqual((expected, hasAlternative), FzfUnicodeForms.ToComposed(text));
    }

    [TestMethod]
    public void ToComposed_MoreThanThirtyMarksOnALetter_KeepsTheText()
    {
        string text = "e" + new string('\u0301', 31);

        Assert.AreEqual((text, false), FzfUnicodeForms.ToComposed(text));
        Assert.IsNull(FzfUnicodeForms.DecomposedAlternative(text));
    }

    [TestMethod]
    public void ToComposed_UnpairedSurrogate_CountsAsTheReplacementCharacter()
    {
        Assert.AreEqual(("\ufffd\u00e9", true), FzfUnicodeForms.ToComposed("\ud800e\u0301"));
        Assert.AreEqual("\ufffde\u0301", FzfUnicodeForms.DecomposedAlternative("\ud800\u00e9"));
    }

    [TestMethod]
    public void DecomposedAlternative_ReturnsNullWhenNothingChanges()
    {
        Assert.AreEqual("cafe\u0301", FzfUnicodeForms.DecomposedAlternative("caf\u00e9"));
        Assert.IsNull(FzfUnicodeForms.DecomposedAlternative("cafe"));
        Assert.IsNull(FzfUnicodeForms.DecomposedAlternative("\u00f8"));
    }
}
