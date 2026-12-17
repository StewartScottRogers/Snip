namespace Snip.Output.UnitTests;

[TestClass]
public sealed class JsonLineWriterTests
{
    [TestMethod]
    public void Write_TwoValues_WritesOneCompactLineEachEvenWhenTheContextIndents()
    {
        using StringWriter output = new() { NewLine = "\r\n" };
        JsonLineWriter writer = new(output);

        writer.Write(new SampleResult("a.txt", 1), IndentedSampleContext.Default.SampleResult);
        writer.Write(new SampleResult("b.txt", 2), IndentedSampleContext.Default.SampleResult);

        Assert.AreEqual("{\"path\":\"a.txt\",\"size\":1}\n{\"path\":\"b.txt\",\"size\":2}\n", output.ToString());
    }

    [TestMethod]
    public void Write_SpecialCharacters_EscapesOnlyWhatJsonRequires()
    {
        Assert.AreEqual(
            "{\"path\":\"a\\\\b\\n\\\"<caf\u00e9>+\",\"size\":0}\n",
            WriteOne("a\\b\n\"<caf\u00e9>+"));
    }

    [TestMethod]
    public void Write_UnpairedSurrogate_WritesTheReplacementCharacter()
    {
        Assert.AreEqual("{\"path\":\"a\\uFFFDb\",\"size\":0}\n", WriteOne("a" + (char)0xD800 + "b"));
    }

    [TestMethod]
    public void Constructor_NullOutput_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JsonLineWriter(null!));
    }

    [TestMethod]
    public void Write_NullTypeInfo_Throws()
    {
        JsonLineWriter writer = new(TextWriter.Null);

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.Write(new SampleResult("a", 0), null!));
    }

    private static string WriteOne(string path)
    {
        using StringWriter output = new();
        new JsonLineWriter(output).Write(new SampleResult(path, 0), IndentedSampleContext.Default.SampleResult);
        return output.ToString();
    }
}
