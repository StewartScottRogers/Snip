using System.Text.Json;

namespace Snip.Output.UnitTests;

[TestClass]
public sealed class JsonLineWriterTests
{
    [TestMethod]
    public async Task WriteLineAsync_BuiltValues_WritesOneCompactValuePerLine()
    {
        using StringWriter output = new();
        JsonLineWriter writer = new(output);

        await writer.WriteLineAsync(json => { json.WriteStartObject(); json.WriteString("path", "src\\a.rs"); json.WriteNumber("size", 3); json.WriteEndObject(); }, CancellationToken.None);
        await writer.WriteLineAsync(json => json.WriteStringValue("é"), CancellationToken.None);

        Assert.AreEqual("{\"path\":\"src\\\\a.rs\",\"size\":3}\n\"\\u00E9\"\n", output.ToString());
    }

    [TestMethod]
    public async Task WriteLineAsync_SourceGeneratedValue_WritesItsPropertiesOnOneLine()
    {
        using StringWriter output = new();
        JsonLineWriter writer = new(output);

        await writer.WriteLineAsync(new JsonLineSample("a.rs", true), JsonLineSampleContext.Default.JsonLineSample, CancellationToken.None);

        Assert.AreEqual("{\"Path\":\"a.rs\",\"IsDirectory\":true}\n", output.ToString());
    }

    [TestMethod]
    public async Task WriteLineAsync_NullBuilder_Throws()
    {
        using StringWriter output = new();
        JsonLineWriter writer = new(output);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => writer.WriteLineAsync(null!, CancellationToken.None));
    }

    [TestMethod]
    public async Task WriteLineAsync_NullTypeInfo_Throws()
    {
        using StringWriter output = new();
        JsonLineWriter writer = new(output);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => writer.WriteLineAsync(new JsonLineSample("a", false), null!, CancellationToken.None));
    }

    [TestMethod]
    public async Task WriteLineAsync_BuilderThatWritesNothing_ThrowsBeforeWriting()
    {
        using StringWriter output = new();
        JsonLineWriter writer = new(output);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => writer.WriteLineAsync(json => json.WriteEndObject(), CancellationToken.None));
        Assert.AreEqual(string.Empty, output.ToString());
    }
}
