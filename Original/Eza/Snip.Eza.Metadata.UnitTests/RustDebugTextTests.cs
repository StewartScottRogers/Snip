using System.Text;
using Snip.UnixPaths;

namespace Snip.Eza.Metadata.UnitTests;

/// <summary>Pins the quoting measured in eza 0.23.5's extended attribute values.</summary>
[TestClass]
public sealed class RustDebugTextTests
{
    [TestMethod]
    [DataRow("it's plain", "\"it's plain\"")]
    [DataRow("a\tb\nc\rd\0e", "\"a\\tb\\nc\\rd\\0e\"")]
    [DataRow("q\"\\", "\"q\\\"\\\\\"")]
    [DataRow("\u0001\u007f\u00a0\u0301\u200b\ufeff\ue000\u0378", "\"\\u{1}\\u{7f}\\u{a0}\\u{301}\\u{200b}\\u{feff}\\u{e000}\\u{378}\"")]
    [DataRow("é😀", "\"é😀\"")]
    public void Quote_Text_EscapesWhatDoesNotPrint(string text, string expected) =>
        Assert.AreEqual(expected, RustDebugText.Quote(text));

    [TestMethod]
    [DataRow("b\u00FF.txt", "\"b\\xFF.txt\"")]
    [DataRow("no\u00E2\u0082x\nq\"", "\"no\\xE2\\x82x\\nq\\\"\"")]
    [DataRow("\u00C3\u00A9\u00EF\u00BF\u00BD\\xFF", "\"\u00E9\uFFFD\\\\xFF\"")]
    [DataRow("", "\"\"")]
    public void QuoteUnixPath_Bytes_WritesThoseThatAreNotUtf8ByTheirNumbers(string bytes, string expected) =>
        Assert.AreEqual(expected, RustDebugText.QuoteUnixPath(PathBytes.TextOf(Encoding.Latin1.GetBytes(bytes))));
}
