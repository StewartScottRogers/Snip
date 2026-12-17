using System.Numerics;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>Pins the Python string behaviour argparse's messages use: str, repr, int, strip and %-formatting.</summary>
[TestClass]
public sealed class PythonTextTests
{
    [TestMethod]
    [DataRow(" \u001c-1_000\t", true, "-1000", DisplayName = "sign, underscores and whitespace")]
    [DataRow("+5", true, "5", DisplayName = "plus sign")]
    [DataRow("\u0663", true, "3", DisplayName = "Arabic-Indic digit")]
    [DataRow("", false, "0", DisplayName = "empty")]
    [DataRow("-", false, "0", DisplayName = "sign alone")]
    [DataRow("_1", false, "0", DisplayName = "leading underscore")]
    [DataRow("1_", false, "0", DisplayName = "trailing underscore")]
    [DataRow("1__0", false, "0", DisplayName = "double underscore")]
    [DataRow("1a", false, "0", DisplayName = "letter")]
    public void TryParseInt_Text_ParsesAsPythonInt(string text, bool parsed, string value)
    {
        bool result = PythonText.TryParseInt(text, out BigInteger number);

        Assert.AreEqual(parsed, result);
        Assert.AreEqual(BigInteger.Parse(value, System.Globalization.CultureInfo.InvariantCulture), number);
    }

    [TestMethod]
    [DataRow("abc", "'abc'", DisplayName = "plain")]
    [DataRow("it's", "\"it's\"", DisplayName = "single quote")]
    [DataRow("'\"", "'\\'\"'", DisplayName = "both quotes")]
    [DataRow("a\\b\t\n\r", "'a\\\\b\\t\\n\\r'", DisplayName = "escapes")]
    [DataRow("\u0001\u00a0\u200b", "'\\x01\\xa0\\u200b'", DisplayName = "unprintable")]
    [DataRow("\U0010ffff\U0001f600", "'\\U0010ffff\U0001f600'", DisplayName = "astral")]
    [DataRow("é ", "'é '", DisplayName = "printable")]
    public void Repr_Text_QuotesAndEscapesAsPython(string text, string expected)
    {
        Assert.AreEqual(expected, PythonText.Repr(text));
    }

    [TestMethod]
    public void Repr_LoneSurrogate_EscapesIt()
    {
        string text = new(new[] { (char)0xd800 });

        Assert.AreEqual("'\\ud800'", PythonText.Repr(text));
    }

    [TestMethod]
    public void Str_Values_FormatAsPythonStr()
    {
        Assert.AreEqual("None", PythonText.Str(null));
        Assert.AreEqual("a", PythonText.Str("a"));
        Assert.AreEqual("True", PythonText.Str(true));
        Assert.AreEqual("False", PythonText.Str(false));
        Assert.AreEqual("12", PythonText.Str(new BigInteger(12)));
        Assert.AreEqual("['a', 1, None]", PythonText.Str(new List<object?> { "a", new BigInteger(1), null }));
    }

    [TestMethod]
    public void PercentFormat_NamesAndPercent_Substitutes()
    {
        Assert.AreEqual("x=1 100%", PythonText.PercentFormat("x=%(x)s 100%%", key => key == "x" ? "1" : "?"));
    }

    [TestMethod]
    [DataRow("%d", DisplayName = "unsupported conversion")]
    [DataRow("%(x)d", DisplayName = "unsupported named conversion")]
    [DataRow("%(x", DisplayName = "unclosed name")]
    [DataRow("%(x)", DisplayName = "missing conversion")]
    [DataRow("50%", DisplayName = "trailing percent")]
    public void PercentFormat_BadTemplate_Throws(string template)
    {
        Assert.ThrowsExactly<FormatException>(() => PythonText.PercentFormat(template, key => key));
    }

    [TestMethod]
    public void Strip_Whitespace_RemovesBothEnds()
    {
        Assert.AreEqual("a b", PythonText.Strip("\u001f a b\u3000"));
        Assert.AreEqual("\u0001a", PythonText.Strip("\u0001a"));
    }
}
