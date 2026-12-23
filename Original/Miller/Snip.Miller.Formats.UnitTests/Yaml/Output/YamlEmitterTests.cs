using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijson --oyaml --no-yarray cat</c>, or <c>--ofs '\xff' put</c> for bytes.</summary>
[TestClass]
public sealed class YamlEmitterTests
{
    [TestMethod]
    [DataRow("", "k: \"\"\n")]
    [DataRow("plain text", "k: plain text\n")]
    [DataRow("it's: y", "k: 'it''s: y'\n")]
    [DataRow("x\u2028y'z", "k: 'x\u2028    y''z'\n")]
    [DataRow("x\u2028", "k: 'x\u2028'\n")]
    [DataRow("x\ny", "k: |-\n    x\n    y\n")]
    [DataRow("x\n", "k: |\n    x\n")]
    [DataRow("x\n\n", "k: |+\n    x\n\n")]
    [DataRow("\n", "k: |4+\n\n")]
    [DataRow(" x\ny", "k: |4-\n     x\n    y\n")]
    [DataRow("x\n y", "k: |-\n    x\n     y\n")]
    [DataRow("x\n\ty", "k: |-\n    x\n    \ty\n")]
    public void WriteDocument_Text_IsWrittenInMlrsStyle(string text, string expected) => Assert.AreEqual(expected, Document("k", MillerValue.FromString(text)));

    [TestMethod]
    [DataRow(128, "{0}: 1\n")]
    [DataRow(129, "? {0}\n: 1\n")]
    public void WriteDocument_KeyOfMoreThan128Bytes_FollowsAQuestionMark(int length, string expected)
    {
        string key = new('k', length);

        Assert.AreEqual(expected.Replace("{0}", key, StringComparison.Ordinal), Document(key, MillerValue.FromInt(1)));
    }

    [TestMethod]
    public void WriteDocument_BytesThatAreNotUtf8_AreTaggedBase64()
    {
        const string longText = "? !!binary |\n    eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eXl5eX\n    l5eXl5eXl5ef8=\n: 1\n";

        Assert.AreEqual("!!binary /w==: !!binary /w==\n", Document("\udcff", MillerValue.FromString("\udcff")));
        Assert.AreEqual(longText, Document(new string('y', 61) + "\udcff", MillerValue.FromInt(1)));
    }

    private static string Document(string key, MillerValue value)
    {
        MillerMap record = new();
        record.Put(key, value);
        StringBuilder output = new();
        YamlEmitter emitter = new(output);
        emitter.WriteDocument(record);
        emitter.EndDocument();
        return output.ToString();
    }
}
