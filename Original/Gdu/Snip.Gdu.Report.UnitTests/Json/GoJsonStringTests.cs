using System.Text;

namespace Snip.Gdu.Report.Json;

/// <summary>Go's json.Marshal of a string, as gdu writes names in an export: measured, a file named <c>a&amp;b</c> was written <c>"a\u0026b"</c>.</summary>
[TestClass]
public sealed class GoJsonStringTests
{
    [TestMethod]
    [DataRow("a&b", "\"a\\u0026b\"")]
    [DataRow("<x>", "\"\\u003cx\\u003e\"")]
    [DataRow("\"\\", "\"\\\"\\\\\"")]
    [DataRow("\n\r\t\u0001", "\"\\n\\r\\t\\u0001\"")]
    [DataRow("\u2028\u2029", "\"\\u2028\\u2029\"")]
    [DataRow("é\U0001F600/", "\"é\U0001F600/\"")]
    public void Append_EscapesAsMarshalDoes(string value, string expected)
    {
        StringBuilder output = new();

        GoJsonString.Append(output, value);

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    public void Append_LoneSurrogate_WritesReplacementCharacter()
    {
        StringBuilder output = new();

        GoJsonString.Append(output, new string('\ud800', 1));

        Assert.AreEqual("\"\uFFFD\"", output.ToString());
    }

    [TestMethod]
    public void Append_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GoJsonString.Append(null!, "a"));
        Assert.ThrowsExactly<ArgumentNullException>(() => GoJsonString.Append(new StringBuilder(), null!));
    }
}
