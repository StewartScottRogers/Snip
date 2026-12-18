namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduYamlReaderTests
{
    // Every expected text was measured from gdu 6.0.0 reading the same file as --config-file.
    [TestMethod]
    [DataRow("a: 1\n  b: 2\n", "yaml: line 2: mapping values are not allowed in this context")]
    [DataRow("a: b: c\n", "yaml: mapping values are not allowed in this context")]
    [DataRow("a: 1\nb\n", "yaml: line 2: could not find expected ':'")]
    [DataRow("- a\n- b\nc\n", "yaml: line 3: could not find expected ':'")]
    [DataRow("a: \"x\n", "yaml: line 2: found unexpected end of stream")]
    [DataRow("\"x", "yaml: found unexpected end of stream")]
    [DataRow("a: \"x\" y\n", "yaml: did not find expected key")]
    [DataRow("\"a\" b: 1\n", "yaml: did not find expected key")]
    [DataRow("top: 1\na: \"x\" y\n", "yaml: line 1: did not find expected key")]
    [DataRow("top: 1\nb:\n  c: \"x\" y\n", "yaml: line 2: did not find expected key")]
    [DataRow("a: 1\n- b\n", "yaml: line 1: did not find expected key")]
    [DataRow("a: [b]]\n", "yaml: did not find expected key")]
    [DataRow("a: [b, c] x\n", "yaml: did not find expected key")]
    [DataRow("- a\nb: 1\n", "yaml: line 1: did not find expected '-' indicator")]
    [DataRow("a:\n  - x\n  b: 1\n", "yaml: line 1: did not find expected '-' indicator")]
    [DataRow("a: [b,,c]\n", "yaml: did not find expected node content")]
    [DataRow("a: [,b]\n", "yaml: did not find expected node content")]
    [DataRow("a: [\n", "yaml: line 1: did not find expected node content")]
    [DataRow("a: {\n", "yaml: line 1: did not find expected node content")]
    [DataRow("a: [b,\n", "yaml: line 1: did not find expected node content")]
    [DataRow("a: {b: 1\n", "yaml: line 1: did not find expected ',' or '}'")]
    [DataRow("a: [b, c\n", "yaml: line 1: did not find expected ',' or ']'")]
    [DataRow("a: [[b]\n", "yaml: line 1: did not find expected ',' or ']'")]
    [DataRow("a: [b, [c]\n", "yaml: line 1: did not find expected ',' or ']'")]
    [DataRow("a: {b: [c}\n", "yaml: did not find expected ',' or ']'")]
    [DataRow("a: [b, {c: d]\n", "yaml: did not find expected ',' or '}'")]
    [DataRow("a: [\"x\"y]\n", "yaml: did not find expected ',' or ']'")]
    [DataRow("a: {b: c: d}\n", "yaml: did not find expected ',' or '}'")]
    public void Read_BadSyntax_GivesYamlV3sError(string text, string expected)
    {
        GduYamlNode? root = GduYamlReader.Read(text, out string? error);

        Assert.IsNull(root);
        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void Read_UnclosedQuoteInAFlow_IsAnEndOfStreamError()
    {
        GduYamlNode? root = GduYamlReader.Read("top: 1\na: ['x\n", out string? error);

        Assert.IsNull(root);
        Assert.AreEqual("yaml: line 2: found unexpected end of stream", error);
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
    public void Read_NestedFlowCollections_ReadsEveryLevel()
    {
        GduYamlMapping root = (GduYamlMapping)GduYamlReader.Read("a: [b, {c: d, e, f:}, [g], 'h', i: j]\n", out _)!;

        GduYamlSequence items = (GduYamlSequence)root.Entries[0].Value;
        Assert.HasCount(5, items.Items);
        GduYamlMapping inner = (GduYamlMapping)items.Items[1];
        Assert.AreEqual("c=d e= f=", string.Join(' ', inner.Entries.Select(entry => entry.Key + "=" + ((GduYamlScalar)entry.Value).Text)));
        Assert.IsInstanceOfType<GduYamlSequence>(items.Items[2]);
        Assert.IsTrue(((GduYamlScalar)items.Items[3]).Quoted);
        GduYamlEntry pair = ((GduYamlMapping)items.Items[4]).Entries[0];
        Assert.AreEqual("i=j", pair.Key + "=" + ((GduYamlScalar)pair.Value).Text);
    }

    [TestMethod]
    public void Read_FlowMappingWithACollectionKey_KeepsTheEntry()
    {
        GduYamlMapping root = (GduYamlMapping)GduYamlReader.Read("a: {[x]: b}\n", out _)!;

        GduYamlEntry entry = ((GduYamlMapping)root.Entries[0].Value).Entries[0];
        Assert.AreEqual("", entry.Key);
        Assert.AreEqual("b", ((GduYamlScalar)entry.Value).Text);
    }

    [TestMethod]
    public void Read_PlainValueOverDeeperLines_FoldsThemWithSpaces()
    {
        GduYamlMapping root = (GduYamlMapping)GduYamlReader.Read("a: 1\n  - b\n  c\nd: \"q\"\n", out _)!;

        Assert.AreEqual("1 - b c", ((GduYamlScalar)root.Entries[0].Value).Text);
        Assert.AreEqual("q", ((GduYamlScalar)root.Entries[1].Value).Text);
    }

    [TestMethod]
    public void Read_PlainRootOverSeveralLines_FoldsThem()
    {
        GduYamlScalar root = (GduYamlScalar)GduYamlReader.Read("x\ny\n", out _)!;

        Assert.AreEqual("x y", root.Text);
    }

    [TestMethod]
    [DataRow("[a]\nb: 1\n")]
    [DataRow("  a: 1\nb: 2\n")]
    public void Read_LinesAfterTheRoot_AreIgnored(string text)
    {
        GduYamlNode? root = GduYamlReader.Read(text, out string? error);

        Assert.IsNull(error);
        Assert.IsNotNull(root);
    }

    [TestMethod]
    public void Read_OnlyComments_IsNull()
    {
        Assert.IsNull(GduYamlReader.Read("# nothing\n\n", out string? error));
        Assert.IsNull(error);
    }
}
