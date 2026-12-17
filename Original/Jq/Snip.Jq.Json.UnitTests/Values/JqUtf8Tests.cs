using System.Text;

namespace Snip.Jq.Json.Values;

/// <summary>Bad UTF-8 in strings, as measured from jq-1.8.2 (<c>jq -c -a .</c>).</summary>
[TestClass]
public sealed class JqUtf8Tests
{
    [TestMethod]
    [DataRow("\u00e2\u0082", "\uFFFD")]
    [DataRow("\u00c0\u00af", "\uFFFD\uFFFD")]
    [DataRow("\u00ed\u00a0\u0080", "\uFFFD")]
    [DataRow("\u00f4\u0090\u0080\u0080", "\uFFFD")]
    [DataRow("a\u00e2\u0082", "a\uFFFD")]
    [DataRow("\u00ff", "\uFFFD")]
    [DataRow("\u00e2a", "\uFFFD")]
    [DataRow("\u00e2\u0082ab", "\uFFFDab")]
    [DataRow("\u00e0\u0080\u0080", "\uFFFD")]
    [DataRow("\u00c3\u00a9\u00f0\u009f\u0098\u0080", "\u00e9\U0001F600")]
    [DataRow("\u00e2\u0082\u00ac", "\u20ac")]
    public void Decode_Bytes_GivesTheTextJqReads(string latin1Bytes, string expected)
    {
        string text = JqUtf8.Decode(Encoding.Latin1.GetBytes(latin1Bytes));

        Assert.AreEqual(expected, text);
    }
}
