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
}
