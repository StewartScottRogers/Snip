using System.Text;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml;

/// <summary>
/// Large and hostile texts. None has a time limit: work that grew faster than the text would take minutes here, and a
/// recursive parser would end the process.
/// </summary>
[TestClass]
public sealed class YamlLimitTests
{
    private const int FiveMegabytes = 5_000_000;

    private static string Repeat(string text, int count) => new StringBuilder(text.Length * count).Insert(0, text, count).ToString();

    private static List<YamlNode> DocumentsOf(string yaml) => YamlTreeText.DocumentsOf(Encoding.UTF8.GetBytes(yaml));

    private static string ErrorOf(string yaml) => Assert.ThrowsExactly<YamlException>(() => DocumentsOf(yaml)).Message;

    /// <summary>Measured with the pinned mlr, also at 10,000 levels, where it finds only that the text is cut off.</summary>
    [TestMethod]
    [DataRow("", "[", "yaml: exceeded max depth of 10000")]
    [DataRow("", "{", "yaml: exceeded max depth of 10000")]
    [DataRow("a: ", "[", "yaml: exceeded max depth of 10000")]
    [DataRow("", "- ", "yaml: exceeded max depth of 10000")]
    [DataRow("", "? ", "yaml: exceeded max depth of 10000")]
    [DataRow("a: x\nb: ", "[", "yaml: line 2: exceeded max depth of 10000")]
    public void ReadDocument_TwentyThousandLevels_ThrowsTheDepthError(string start, string opening, string message)
    {
        Assert.AreEqual(message, ErrorOf(start + Repeat(opening, 20000)));
    }

    [TestMethod]
    public void ReadDocument_DeepestAllowedLevels_GivesEveryLevel()
    {
        YamlNode node = Assert.ContainsSingle(DocumentsOf(Repeat("- ", 10000) + Repeat("[k: ", 10000) + "x" + Repeat("]", 10000)));

        int levels = 0;
        while (node is YamlCollectionNode)
        {
            node = node is YamlSequenceNode sequence ? sequence.Items[0] : ((YamlMappingNode)node).Entries[0].Value;
            levels++;
        }

        Assert.AreEqual(30000, levels);
        Assert.AreEqual("x", ((YamlScalarNode)node).Value);
    }

    [TestMethod]
    [DataRow("", "", 5)]
    [DataRow("'", "'", 1)]
    [DataRow("\"", "\"", 1)]
    [DataRow("|-\n  ", "", 1)]
    public void ReadDocument_MegabytesInOneLine_GivesTheScalar(string opening, string closing, int megabytes)
    {
        string value = Repeat("word ", megabytes * 200000) + "end";

        YamlMappingNode mapping = (YamlMappingNode)Assert.ContainsSingle(DocumentsOf("a: " + opening + value + closing));

        Assert.AreEqual(value, ((YamlScalarNode)mapping.Entries[0].Value).Value);
    }

    [TestMethod]
    public void ReadDocument_MegabyteOfPairsInOneLine_GivesEveryItem()
    {
        YamlSequenceNode sequence = (YamlSequenceNode)Assert.ContainsSingle(DocumentsOf("[" + Repeat("[a: b],", 150000) + "]"));

        Assert.HasCount(150000, sequence.Items);
    }

    [TestMethod]
    public void ReadDocument_FiveMegabytesInManyLines_GivesEveryItem()
    {
        YamlSequenceNode sequence = (YamlSequenceNode)Assert.ContainsSingle(DocumentsOf(Repeat("- a: x\n  b: y\n", FiveMegabytes / 14)));

        Assert.HasCount(FiveMegabytes / 14, sequence.Items);
    }

    [TestMethod]
    public void ReadDocument_OneScalarOverManyLines_JoinsThem()
    {
        YamlScalarNode scalar = (YamlScalarNode)Assert.ContainsSingle(DocumentsOf(Repeat("w\n\n", 400000)));

        Assert.AreEqual(799999, scalar.Value.Length);
    }

    /// <summary>Texts that repeat what costs the most: anchors, handles, comments, blank lines, deep indents and long keys.</summary>
    [TestMethod]
    [DataRow("- &a", " x\n", 100000, true)]
    [DataRow("%TAG !t", "! p\n", 100000, true)]
    [DataRow("# c\n", "", 300000, false)]
    [DataRow("- x # c\n", "", 100000, false)]
    [DataRow(" \n", "", 500000, false)]
    public void ReadDocument_ManyOfOneThing_Ends(string start, string end, int count, bool numbered)
    {
        StringBuilder text = new();
        for (int i = 0; i < count; i++)
        {
            text.Append(start).Append(numbered ? i.ToString("x", System.Globalization.CultureInfo.InvariantCulture) : string.Empty).Append(end);
        }

        text.Append(start[0] == '%' ? "--- x\n" : "- x\n");

        Assert.HasCount(1, DocumentsOf(text.ToString()));
    }

    [TestMethod]
    public void ReadDocument_ManyDeepIndents_Ends()
    {
        string lines = Repeat(Repeat("- ", 5000) + "x\n", 50);

        YamlSequenceNode sequence = (YamlSequenceNode)Assert.ContainsSingle(DocumentsOf(lines));

        Assert.HasCount(50, sequence.Items);
    }

    [TestMethod]
    public void ReadDocument_KeysOf1024Characters_AreTheLongestTaken()
    {
        string longest = new('k', 1024);

        YamlMappingNode mapping = (YamlMappingNode)Assert.ContainsSingle(DocumentsOf(Repeat(longest + ": x\n", 500)));

        Assert.HasCount(500, mapping.Entries);
        Assert.AreEqual("yaml: could not find expected ':'", ErrorOf("a: x\n" + longest + "k: x\n").Replace("line 2: ", string.Empty, StringComparison.Ordinal));
    }

    /// <summary>A long prefix joined to each tag would need 20 GB.</summary>
    [TestMethod]
    public void ReadDocument_LongTagPrefixUsedManyTimes_SharesThePrefix()
    {
        string yaml = "%TAG !e! " + new string('p', 200000) + "\n---\n" + Repeat("- !e!s x\n", 100000);

        YamlSequenceNode sequence = (YamlSequenceNode)Assert.ContainsSingle(DocumentsOf(yaml));

        Assert.AreEqual(200001, sequence.Items[99999].Tag!.ToString().Length);
    }
}
