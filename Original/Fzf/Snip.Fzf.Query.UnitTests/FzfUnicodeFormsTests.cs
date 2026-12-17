namespace Snip.Fzf.Query;

[TestClass]
public sealed class FzfUnicodeFormsTests
{
    [TestMethod]
    [DataRow("caf\u00e9", "caf\u00e9", true)]
    [DataRow("cafe\u0301", "caf\u00e9", true)]
    [DataRow("\u00e9e\u0301", "\u00e9e\u0301", false)]
    public void ToComposed_ComposesOnlyAComposedOrDecomposedText(string text, string expected, bool hasAlternative)
    {
        Assert.AreEqual((expected, hasAlternative), FzfUnicodeForms.ToComposed(text));
    }

    [TestMethod]
    public void DecomposedAlternative_ReturnsNullWhenNothingChanges()
    {
        Assert.AreEqual("cafe\u0301", FzfUnicodeForms.DecomposedAlternative("caf\u00e9"));
        Assert.IsNull(FzfUnicodeForms.DecomposedAlternative("cafe"));
    }
}
