using System.Text;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml;

[TestClass]
public sealed class YamlDocumentReaderStreamTests
{
    /// <summary>Gives one byte at a time, as a slow pipe may.</summary>
    private sealed class OneByteStream(byte[] content) : MemoryStream(content)
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, 1));
    }

    [TestMethod]
    public void ReadDocument_BytesArriveOneByOne_JoinsCharacters()
    {
        string yaml = "a: \u00e9\u20ac\U0001F600\n";
        byte[] utf16 = [0xFF, 0xFE, .. Encoding.Unicode.GetBytes(yaml)];

        foreach (byte[] bytes in new[] { Encoding.UTF8.GetBytes(yaml), utf16 })
        {
            YamlMappingNode mapping = (YamlMappingNode)new YamlDocumentReader(new OneByteStream(bytes)).ReadDocument()!;

            Assert.AreEqual("\u00e9\u20ac\U0001F600", ((YamlScalarNode)mapping.Entries[0].Value).Value);
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("\n")]
    [DataRow("# c")]
    public void ReadDocument_NoDocument_GivesNullEachTime(string yaml)
    {
        YamlDocumentReader reader = new(new MemoryStream(Encoding.UTF8.GetBytes(yaml)));

        Assert.IsNull(reader.ReadDocument());
        Assert.IsNull(reader.ReadDocument());
    }

    [TestMethod]
    public void ReadDocument_ErrorInLaterDocument_GivesEarlierOnesFirst()
    {
        YamlDocumentReader reader = new(new MemoryStream("a: x\n---\nb: y\n---\n- c\nd: z\n"u8.ToArray()));

        Assert.IsNotNull(reader.ReadDocument());
        Assert.IsNotNull(reader.ReadDocument());
        Assert.AreEqual("yaml: line 4: did not find expected '-' indicator", Assert.ThrowsExactly<YamlException>(reader.ReadDocument).Message);
    }

    /// <summary>Measured: mlr decodes 512 bytes at a time, so a byte it cannot take there hides an earlier mistake.</summary>
    [TestMethod]
    [DataRow(500, "yaml: control characters are not allowed")]
    [DataRow(600, "yaml: mapping values are not allowed in this context")]
    public void ReadDocument_BadByteAfterMistake_IsReportedWhenInTheSame512Bytes(int padding, string message)
    {
        string yaml = "a: b: c\n".PadRight(padding, '#') + "\u0001";

        YamlException error = Assert.ThrowsExactly<YamlException>(() => YamlTreeText.DocumentsOf(Encoding.UTF8.GetBytes(yaml)));

        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void ReadDocument_EmptyDocuments_GivesAnEmptyScalarForEach()
    {
        List<YamlNode> documents = YamlTreeText.DocumentsOf("---\n---\n...\n---\n%YAML 1.1\n---\n%TAG !e! x\n---\n"u8.ToArray());

        Assert.HasCount(5, documents);
        Assert.IsTrue(documents.TrueForAll(document => document is YamlScalarNode { Value: "", Style: YamlScalarStyle.Plain }));
    }

    /// <summary>Measured with 510, 511, 512 and 600 spaces: mlr takes each as a comment.</summary>
    [TestMethod]
    [DataRow(510)]
    [DataRow(511)]
    [DataRow(512)]
    [DataRow(600)]
    public void ReadDocument_CommentFarFromItsToken_IsSkipped(int spaces)
    {
        string yaml = "a: 'x'" + new string(' ', spaces) + "# c\nb: y\n";

        Assert.AreEqual("{\"a\": \"x\", \"b\": \"y\"}", YamlTreeText.JsonLinesOf(Encoding.UTF8.GetBytes(yaml)));
    }

    [TestMethod]
    public void ReadDocument_TopScalarBeforeAMarker_EndsAtTheMarker()
    {
        List<YamlNode> documents = YamlTreeText.DocumentsOf("--- x\ny\n--- z\n"u8.ToArray());

        CollectionAssert.AreEqual(new[] { "x y", "z" }, documents.Select(document => ((YamlScalarNode)document).Value).ToArray());
    }
}
