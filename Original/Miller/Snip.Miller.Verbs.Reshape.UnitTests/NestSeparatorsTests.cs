namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestSeparatorsTests
{
    [TestMethod]
    [DataRow("pipe", "|")]
    [DataRow("semicolon", ";")]
    [DataRow("tab", "\\t")]
    [DataRow("usv_fs", "\\xe2\\x90\\x9f")]
    [DataRow("~", "~")]
    public void FromArgument_Name_GivesMillersSeparator(string argument, string expected)
    {
        string separator = NestSeparators.FromArgument(argument);

        Assert.AreEqual(expected, separator);
    }
}
