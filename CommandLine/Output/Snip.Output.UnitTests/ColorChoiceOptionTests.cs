namespace Snip.Output.UnitTests;

[TestClass]
public sealed class ColorChoiceOptionTests
{
    [TestMethod]
    [DataRow("auto", ColorChoice.Auto)]
    [DataRow("always", ColorChoice.Always)]
    [DataRow("never", ColorChoice.Never)]
    public void TryParse_AcceptedValue_ReturnsItsChoice(string value, ColorChoice expected)
    {
        bool parsed = ColorChoiceOption.TryParse(value, out ColorChoice choice);

        Assert.IsTrue(parsed);
        Assert.AreEqual(expected, choice);
    }

    [TestMethod]
    [DataRow("Always")]
    [DataRow("yes")]
    public void TryParse_OtherValue_ReturnsFalseAndAuto(string value)
    {
        bool parsed = ColorChoiceOption.TryParse(value, out ColorChoice choice);

        Assert.IsFalse(parsed);
        Assert.AreEqual(ColorChoice.Auto, choice);
    }

    [TestMethod]
    public void AcceptedValues_ListsAutoAlwaysNever()
    {
        IReadOnlyList<string> values = ColorChoiceOption.AcceptedValues;

        CollectionAssert.AreEqual(new[] { "auto", "always", "never" }, values.ToArray());
    }

    [TestMethod]
    public void TryParse_NullValue_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColorChoiceOption.TryParse(null!, out _));
    }
}
