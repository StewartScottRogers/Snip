namespace Snip.Output.UnitTests;

[TestClass]
public sealed class TextLineWriterTests
{
    [TestMethod]
    [DataRow(TextLineWriter.NewLine, "a\nb\n")]
    [DataRow(TextLineWriter.Nul, "a\0b\0")]
    public async Task WriteLineAsync_TwoResults_EndsEachWithTheTerminator(string terminator, string expected)
    {
        using StringWriter output = new();
        TextLineWriter writer = new(output, terminator);

        await writer.WriteLineAsync("a", CancellationToken.None);
        await writer.WriteLineAsync("b", CancellationToken.None);

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    public async Task WriteLineAsync_NullText_Throws()
    {
        using StringWriter output = new();
        TextLineWriter writer = new(output, TextLineWriter.NewLine);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => writer.WriteLineAsync(null!, CancellationToken.None));
    }
}
