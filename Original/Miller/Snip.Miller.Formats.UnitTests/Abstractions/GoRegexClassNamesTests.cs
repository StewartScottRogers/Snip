namespace Snip.Miller.Formats.Abstractions;

/// <summary>Names measured with mlr 6.24.0: <c>mlr --idkvp --ifs-regex '\p{NAME}' cat</c>.</summary>
[TestClass]
public sealed class GoRegexClassNamesTests
{
    [TestMethod]
    [DataRow("Lu", true)]
    [DataRow("^Greek", true)]
    [DataRow("GREEK", true)]
    [DataRow("gr eek", true)]
    [DataRow("Uppercase_Letter", true)]
    [DataRow("uppercase letter", true)]
    [DataRow("aScii", true)]
    [DataRow("Old_Italic", false)]
    [DataRow("Olditalic", false)]
    [DataRow("SignWriting", false)]
    [DataRow("Garay", false)]
    [DataRow("_", false)]
    public void IsUnicode_Name_MatchesMlr(string name, bool expected) => Assert.AreEqual(expected, GoRegexClassNames.IsUnicode(name));

    [TestMethod]
    [DataRow("alpha", true)]
    [DataRow("^word", true)]
    [DataRow("Alpha", false)]
    public void IsPosix_Name_MatchesMlr(string name, bool expected) => Assert.AreEqual(expected, GoRegexClassNames.IsPosix(name));
}
