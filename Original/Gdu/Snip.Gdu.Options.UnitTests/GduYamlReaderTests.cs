namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduYamlReaderTests
{
    [TestMethod]
    [DataRow("a: 1\n  b: 2\n", "yaml: line 2: mapping values are not allowed in this context")]
    [DataRow("a: 1\nb\n", "yaml: line 2: could not find expected ':'")]
    [DataRow("a: \"x\n", "yaml: line 1: found unexpected end of stream")]
    [DataRow("a: \"x\" y\n", "yaml: line 1: did not find expected key")]
    [DataRow("a: {b}\n", "yaml: line 1: did not find expected ',' or '}'")]
    [DataRow("a: {b: 1\n", "yaml: line 1: did not find expected node content")]
    [DataRow("a: [b,,c]\n", "yaml: line 1: did not find expected node content")]
    [DataRow("a: 1\n- b\n", "yaml: line 2: did not find expected <document start>")]
    [DataRow("\"a\" b: 1\n", "yaml: line 1: did not find expected key")]
    public void Read_BadSyntax_GivesAYamlLineError(string text, string expected)
    {
        Assert.IsNull(GduYamlReader.Read(text, out string? error));
        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void Read_QuotedKeysFlowItemsAndComments_ReadsEachScalar()
    {
        GduYamlMapping root = (GduYamlMapping)GduYamlReader.Read(
            "\"k#1\": 'v # x' # c\r\n'k2': [\"a,b\", 'c', d, ]\nk3: \"q\\\"\\n\\\\\"\nk4: a:b\nk5: 'it''s'\nk6:\n- - x\n", out _)!;

        Assert.AreEqual("k#1|v # x", root.Entries[0].Key + "|" + ((GduYamlScalar)root.Entries[0].Value).Text);
        GduYamlSequence flow = (GduYamlSequence)root.Entries[1].Value;
        Assert.AreEqual("a,b|c|d", string.Join('|', flow.Items.Select(item => ((GduYamlScalar)item).Text)));
        Assert.AreEqual("q\"\n\\", ((GduYamlScalar)root.Entries[2].Value).Text);
        Assert.AreEqual("a:b", ((GduYamlScalar)root.Entries[3].Value).Text);
        Assert.AreEqual("it's", ((GduYamlScalar)root.Entries[4].Value).Text);
        Assert.IsInstanceOfType<GduYamlSequence>(((GduYamlSequence)root.Entries[5].Value).Items[0]);
    }

    [TestMethod]
    public void Read_OnlyComments_IsNull()
    {
        Assert.IsNull(GduYamlReader.Read("# nothing\n\n", out string? error));
        Assert.IsNull(error);
    }
}
