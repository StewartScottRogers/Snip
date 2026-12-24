using System.Text;

namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0's <c>template -t</c>.</summary>
[TestClass]
public sealed class TemplateFileHeaderTests
{
    [TestMethod]
    [DataRow("a,b,c\n1,2,3\n", new[] { "a", "b", "c" })]
    [DataRow("a,b", new[] { "a", "b" })]
    [DataRow("a,\n", new[] { "a", "" })]
    [DataRow("a,", new[] { "a", "" })]
    [DataRow("a\r", new[] { "a" })]
    [DataRow("a\r\nb\r\n", new[] { "a" })]
    [DataRow("\nq,r\n", new[] { "" })]
    [DataRow("\r\n", new[] { "" })]
    [DataRow("\r", new[] { "" })]
    [DataRow("\"a\",\"b \"\"q\"\" x\",c\r\n", new[] { "a", "b \"q\" x", "c" })]
    [DataRow("\"a\nb\",c\n", new[] { "a\nb", "c" })]
    [DataRow("\"a\r\n\n b\"", new[] { "a\n\n b" })]
    [DataRow("\"a,b\"\n", new[] { "a,b" })]
    [DataRow("\"a\"\r", new[] { "a" })]
    public void Read_FirstRecord_GivesItsNames(string text, string[] expected) => Assert.AreSequenceEqual(expected, Read(text));

    [TestMethod]
    [DataRow("", "EOF")]
    [DataRow("a,b\"c\n", "parse error on line 1, column 4: bare \" in non-quoted-field")]
    [DataRow("\"a\"b,c\n", "parse error on line 1, column 3: extraneous or missing \" in quoted-field")]
    [DataRow("é,\"é\"x\n", "parse error on line 1, column 7: extraneous or missing \" in quoted-field")]
    [DataRow("\"a\n", "parse error on line 1, column 4: extraneous or missing \" in quoted-field")]
    [DataRow("\"abc", "parse error on line 1, column 5: extraneous or missing \" in quoted-field")]
    [DataRow("\"ab\nc", "record on line 1; parse error on line 2, column 2: extraneous or missing \" in quoted-field")]
    [DataRow("\"a\nb\"x,c\n", "record on line 1; parse error on line 2, column 2: extraneous or missing \" in quoted-field")]
    public void Read_BadHeader_GivesGosMessage(string text, string expected) =>
        Assert.AreEqual(expected, Assert.ThrowsExactly<FormatException>(() => Read(text)).Message);

    /// <summary>mlr reads no more than its first 4,096 bytes when they hold the header, so it answers for a file of any size and a pipe still being written.</summary>
    [TestMethod]
    public void Read_HeaderInTheFirstBytes_ReadsNoFurther()
    {
        OneReadFile file = new("a,b\n1,2\n"u8.ToArray());

        Assert.AreSequenceEqual(["a", "b"], TemplateFileHeader.Read(file));
        Assert.AreEqual((1, 4096), (file.Reads, file.LargestRead));
    }

    [TestMethod]
    [DataRow(4095)]
    [DataRow(4096)]
    [DataRow(4097)]
    [DataRow(10_000)]
    public void Read_NameLongerThanTheBuffer_IsWhole(int length)
    {
        string name = new('x', length);

        Assert.AreSequenceEqual([name, "é"], Read($"{name},é\r\n1,2\n"));
    }

    [TestMethod]
    [DataRow(new byte[] { 0xEF, 0xBF, 0xBD, (byte)',', (byte)'b' }, new[] { "\uFFFD", "b" }, DisplayName = "a real U+FFFD")]
    [DataRow(new byte[] { 0xEF, 0xBB, 0xBF, (byte)'a', 0, (byte)'\n' }, new[] { "\uFEFFa\0" }, DisplayName = "a mark and a zero byte")]
    [DataRow(new byte[] { (byte)'a', (byte)'\n', 0xE9 }, new[] { "a" }, DisplayName = "Latin-1 below the header")]
    public void Read_UnusualBytes_AreKept(byte[] bytes, string[] expected) => Assert.AreSequenceEqual(expected, TemplateFileHeader.Read(new MemoryStream(bytes)));

    /// <summary>mlr keeps the byte; snip would write U+FFFD in its place, so it says so. A fault in the header itself comes first.</summary>
    [TestMethod]
    [DataRow(new byte[] { (byte)'b', (byte)',', 0xE9 }, "a field name has a byte that is not UTF-8, which snip cannot keep yet")]
    [DataRow(new byte[] { 0xFF, 0xFE, (byte)'a', 0, (byte)'\n', 0 }, "a field name has a byte that is not UTF-8, which snip cannot keep yet")]
    [DataRow(new byte[] { 0xE9, (byte)',', (byte)'"', (byte)'a' }, "parse error on line 1, column 5: extraneous or missing \" in quoted-field")]
    public void Read_ByteThatIsNotUtf8_IsRefused(byte[] bytes, string expected) =>
        Assert.AreEqual(expected, Assert.ThrowsExactly<FormatException>(() => TemplateFileHeader.Read(new MemoryStream(bytes))).Message);

    private static IReadOnlyList<string> Read(string text) => TemplateFileHeader.Read(new MemoryStream(Encoding.UTF8.GetBytes(text)));

    /// <summary>A file that fails when it is read a second time.</summary>
    private sealed class OneReadFile(byte[] bytes) : MemoryStream(bytes)
    {
        public int Reads { get; private set; }

        public int LargestRead { get; private set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            this.Reads++;
            this.LargestRead = Math.Max(this.LargestRead, count);
            return this.Reads == 1 ? base.Read(buffer, offset, count) : throw new IOException("read x: input/output error");
        }
    }
}
