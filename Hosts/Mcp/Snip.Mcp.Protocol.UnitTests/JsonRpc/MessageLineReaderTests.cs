using System.Text;

namespace Snip.Mcp.Protocol.JsonRpc;

[TestClass]
public sealed class MessageLineReaderTests(TestContext testContext)
{
    [TestMethod]
    public async Task ReadLineAsync_SeveralLines_ReturnsEachWithoutItsNewline()
    {
        MessageLineReader reader = new(new MemoryStream("one\ntwo\n"u8.ToArray()));

        Assert.AreEqual("one", await ReadTextAsync(reader));
        Assert.AreEqual("two", await ReadTextAsync(reader));
        Assert.IsNull(await ReadTextAsync(reader));
    }

    [TestMethod]
    public async Task ReadLineAsync_LastLineWithoutNewline_ReturnsIt()
    {
        MessageLineReader reader = new(new MemoryStream("one\ntwo"u8.ToArray()));

        Assert.AreEqual("one", await ReadTextAsync(reader));
        Assert.AreEqual("two", await ReadTextAsync(reader));
        Assert.IsNull(await ReadTextAsync(reader));
    }

    [TestMethod]
    public async Task ReadLineAsync_BlankLines_SkipsThem()
    {
        MessageLineReader reader = new(new MemoryStream("\n \t\r\none\n\r\n"u8.ToArray()));

        Assert.AreEqual("one", await ReadTextAsync(reader));
        Assert.IsNull(await ReadTextAsync(reader));
    }

    [TestMethod]
    public async Task ReadLineAsync_LineSplitAcrossReads_JoinsIt()
    {
        MessageLineReader reader = new(new SingleByteInputStream("first\nsecond\n"u8.ToArray()));

        Assert.AreEqual("first", await ReadTextAsync(reader));
        Assert.AreEqual("second", await ReadTextAsync(reader));
        Assert.IsNull(await ReadTextAsync(reader));
    }

    [TestMethod]
    public async Task ReadLineAsync_LineOfMaximumLength_ReturnsIt()
    {
        MessageLineReader reader = new(new MemoryStream(CreateLine(MessageLineReader.MaximumLineLength)));

        byte[]? line = await reader.ReadLineAsync(testContext.CancellationToken);

        Assert.IsNotNull(line);
        Assert.HasCount(MessageLineReader.MaximumLineLength, line);
    }

    [TestMethod]
    public async Task ReadLineAsync_LinePastMaximumLength_ThrowsAndThenReadsTheLineAfterIt()
    {
        byte[] input = [.. CreateLine(MessageLineReader.MaximumLineLength + 1), .. "next\n"u8];
        MessageLineReader reader = new(new MemoryStream(input));

        JsonRpcException exception = await Assert.ThrowsExactlyAsync<JsonRpcException>(() => ReadTextAsync(reader));

        Assert.AreEqual(JsonRpcErrorCodes.InvalidRequest, exception.Code);
        Assert.AreEqual("Invalid Request: the message is longer than 4194304 bytes.", exception.Message);
        Assert.IsNull(exception.Id);
        Assert.AreEqual("next", await ReadTextAsync(reader));
    }

    [TestMethod]
    public async Task ReadLineAsync_InputEndsInsideLinePastMaximumLength_ThrowsAndThenReturnsNull()
    {
        MessageLineReader reader = new(new MemoryStream(CreateLine(MessageLineReader.MaximumLineLength + 1)[..^1]));

        await Assert.ThrowsExactlyAsync<JsonRpcException>(() => ReadTextAsync(reader));

        Assert.IsNull(await ReadTextAsync(reader));
    }

    private static byte[] CreateLine(int length)
    {
        byte[] line = new byte[length + 1];
        Array.Fill(line, (byte)'x');
        line[^1] = (byte)'\n';
        return line;
    }

    private async Task<string?> ReadTextAsync(MessageLineReader reader) =>
        await reader.ReadLineAsync(testContext.CancellationToken) is { } line ? Encoding.UTF8.GetString(line) : null;
}
