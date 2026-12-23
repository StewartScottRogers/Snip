namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each text was measured with mlr 6.24.0: <c>mlr --ijson --oyaml cat</c>.</summary>
[TestClass]
public sealed class YamlDoubleQuotedTextTests
{
    [TestMethod]
    [DataRow("x y", "\"x y\"")]
    [DataRow("\0\a\b\v\f\r\u001b\u0001\"\\\u0085\u2028\n ", "\"\\0\\a\\b\\v\\f\\r\\e\\x01\\\"\\\\\\N\\L\\n \"")]
    [DataRow("\uffff", "\"\\uFFFF\"")]
    [DataRow("\ud83d\ude00", "\"\\U0001F600\"")]
    [DataRow("\ufeffa\u00a0", "\"\\uFEFF\\x61\\_\"")]
    public void Quote_Text_EscapesWhatMlrEscapes(string text, string expected) => Assert.AreEqual(expected, YamlDoubleQuotedText.Quote(text));
}
