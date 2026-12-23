using System.Text;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml;

[TestClass]
public sealed class YamlNodeTests
{
    private static YamlNode OnlyDocumentOf(string yaml) => Assert.ContainsSingle(YamlTreeText.DocumentsOf(Encoding.UTF8.GetBytes(yaml)));

    private static List<YamlNode> ValuesOf(string yaml) => [.. ((YamlMappingNode)OnlyDocumentOf(yaml)).Entries.Select(entry => entry.Value)];

    [TestMethod]
    public void Style_ScalarsOfEachKind_IsAsWritten()
    {
        List<YamlNode> values = ValuesOf("a: x\nb: 'x'\nc: \"x\"\nd: |\n  x\ne: >\n  x\nf:\n");

        CollectionAssert.AreEqual(
            new[]
            {
                YamlScalarStyle.Plain, YamlScalarStyle.SingleQuoted, YamlScalarStyle.DoubleQuoted, YamlScalarStyle.Literal,
                YamlScalarStyle.Folded, YamlScalarStyle.Plain,
            },
            values.Select(value => ((YamlScalarNode)value).Style).ToArray());
    }

    [TestMethod]
    public void Style_CollectionsOfEachKind_IsAsWritten()
    {
        List<YamlNode> values = ValuesOf("a: [x]\nb: {x: y}\nc:\n  - x\nd:\n- x\ne:\n  x: y\n");

        CollectionAssert.AreEqual(
            new[] { YamlCollectionStyle.Flow, YamlCollectionStyle.Flow, YamlCollectionStyle.Block, YamlCollectionStyle.Block, YamlCollectionStyle.Block },
            values.Select(value => ((YamlCollectionNode)value).Style).ToArray());
    }

    [TestMethod]
    public void Line_NodesAfterCommentsAndLongScalars_CountsFromOne()
    {
        YamlMappingNode mapping = (YamlMappingNode)OnlyDocumentOf("# c\na: x\n  y\n\nb:\n  # d\n  - z\n  - |\n    t\nc: *p\n".Replace("*p", "[w,\n v]", StringComparison.Ordinal));

        Assert.AreEqual(2, mapping.Line);
        CollectionAssert.AreEqual(new long[] { 2, 5, 10 }, mapping.Entries.Select(entry => entry.Key.Line).ToArray());
        CollectionAssert.AreEqual(new long[] { 2, 7, 10 }, mapping.Entries.Select(entry => entry.Value.Line).ToArray());
        CollectionAssert.AreEqual(new long[] { 7, 8 }, ((YamlSequenceNode)mapping.Entries[1].Value).Items.Select(item => item.Line).ToArray());
        CollectionAssert.AreEqual(new long[] { 10, 11 }, ((YamlSequenceNode)mapping.Entries[2].Value).Items.Select(item => item.Line).ToArray());
    }

    [TestMethod]
    public void Tag_WrittenInEachForm_IsShortenedAndHandlesAreReplaced()
    {
        List<YamlNode> values = ValuesOf("%TAG !e! tag:e,1:\n---\na: !!int x\nb: !<tag:yaml.org,2002:mine> x\nc: !e!t%20u x\nd: !v [x]\ne: ! x\nf: x\ng: !w {x: y}\n");

        CollectionAssert.AreEqual(
            new[] { "!!int", "!!mine", "tag:e,1:t u", "!v", null, null, "!w" },
            values.Select(value => value.Tag?.ToString()).ToArray());
    }

    [TestMethod]
    public void Is_TagsOfAnyLength_ComparesTheShortForm()
    {
        List<YamlNode> values = ValuesOf($"%TAG !e! tag:yaml.\n---\na: !!str x\nb: !e!org,2002:str x\nc: !{new string('t', 100)} x\n");

        Assert.IsTrue(values[0].Tag!.Is("!!str"));
        Assert.IsTrue(values[1].Tag!.Is("!!str"));
        Assert.IsFalse(values[1].Tag!.Is("!!seq"));
        Assert.IsFalse(values[2].Tag!.Is("!!str"));
    }

    [TestMethod]
    public void Anchor_OnEachKindOfNode_IsKeptAndAliasesPointToTheNode()
    {
        List<YamlNode> values = ValuesOf("a: &p x\nb: &q [x]\nc: &r {x: y}\nd: !t &s\ne: *q\nf: x\n");

        CollectionAssert.AreEqual(new[] { "p", "q", "r", "s", null, null }, values.Select(value => value.Anchor).ToArray());
        YamlAliasNode alias = Assert.IsInstanceOfType<YamlAliasNode>(values[4]);
        Assert.AreEqual("q", alias.Name);
        Assert.AreSame(values[1], alias.Target);
        Assert.AreEqual(5, alias.Line);
    }

    [TestMethod]
    public void Target_AliasInsideItsOwnAnchor_IsTheCollectionAroundIt()
    {
        YamlSequenceNode sequence = (YamlSequenceNode)OnlyDocumentOf("&p [x, *p]");

        Assert.AreSame(sequence, ((YamlAliasNode)sequence.Items[1]).Target);
    }

    [TestMethod]
    public void Entries_RepeatedAndMergeKeys_KeepsThemAsWritten()
    {
        YamlMappingNode mapping = (YamlMappingNode)OnlyDocumentOf("a: x\na: y\n<<: {b: z}\n");

        CollectionAssert.AreEqual(new[] { "a", "a", "<<" }, mapping.Entries.Select(entry => ((YamlScalarNode)entry.Key).Value).ToArray());
    }

    [TestMethod]
    public void Entries_KeysThatAreCollections_AreKept()
    {
        YamlMappingNode mapping = (YamlMappingNode)OnlyDocumentOf("[a, b]: c\n? {d: e}\n: f\n");

        Assert.IsInstanceOfType<YamlSequenceNode>(mapping.Entries[0].Key);
        Assert.IsInstanceOfType<YamlMappingNode>(mapping.Entries[1].Key);
    }
}
