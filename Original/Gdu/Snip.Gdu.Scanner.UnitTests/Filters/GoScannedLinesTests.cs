using System.Text;
using Snip.UnixPaths;

namespace Snip.Gdu.Scanner.Filters;

/// <summary>Lines at Go's limit, as gdu 6.0.0 took and refused them in an <c>-X</c> file on Windows and on Linux.</summary>
[TestClass]
public sealed class GoScannedLinesTests
{
    [TestMethod]
    [DataRow(65535, "")]
    [DataRow(65535, "\n")]
    [DataRow(65534, "\r\n")]
    public void TryRead_LongestLine_IsRead(int length, string lineEnd)
    {
        string line = new('a', length);

        Assert.AreSequenceEqual([line + lineEnd.TrimEnd('\n'), "b"], Read(line + (lineEnd.Length == 0 ? "\n" : lineEnd) + "b"));
        Assert.AreSequenceEqual([line + lineEnd.TrimEnd('\n')], Read(line + lineEnd));
    }

    [TestMethod]
    [DataRow(65536, "")]
    [DataRow(65536, "\n")]
    [DataRow(65535, "\r\n")]
    [DataRow(65537, "")]
    [DataRow(200000, "\n")]
    public void TryRead_LongerLine_IsRefusedAfterTheLinesBefore(int length, string lineEnd)
    {
        GoScannedLines lines = new(new MemoryStream(Encoding.UTF8.GetBytes("x\n" + new string('a', length) + lineEnd)));

        Assert.IsTrue(lines.TryRead(out string first));
        Assert.AreEqual("x", first);
        Assert.AreEqual("bufio.Scanner: token too long", Assert.ThrowsExactly<ScanFilterException>(() => lines.TryRead(out _)).Message);
    }

    [TestMethod]
    [DataRow("", "")]
    [DataRow("\n", "[]")]
    [DataRow("a\n\nb\n", "[a][][b]")]
    [DataRow("a\rb\r\nc", "[a\rb\r][c]")]
    [DataRow("\uFEFFa\0b", "[\uFEFFa\0b]")]
    public void TryRead_Text_EndsALineAtALineFeedAlone(string text, string expected) =>
        Assert.AreEqual(expected, string.Concat(Read(text).Select(line => $"[{line}]")));

    [TestMethod]
    public void TryRead_ByteOutsideUtf8_IsKept()
    {
        GoScannedLines lines = new(new MemoryStream([(byte)'a', 0xFF, (byte)'\n']));

        Assert.IsTrue(lines.TryRead(out string line));
        Assert.AreSequenceEqual(new byte[] { (byte)'a', 0xFF }, PathBytes.Of(line));
    }

    private static List<string> Read(string text)
    {
        GoScannedLines lines = new(new MemoryStream(Encoding.UTF8.GetBytes(text)));
        List<string> read = [];
        while (lines.TryRead(out string line))
        {
            read.Add(line);
        }

        return read;
    }
}
