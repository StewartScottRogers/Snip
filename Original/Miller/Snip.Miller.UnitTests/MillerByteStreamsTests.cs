using System.IO.Compression;
using System.Text;
using Snip.Cancellation;
using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>
/// Bytes that are not UTF-8 through a whole run (ADR-0420). Every expected output but those at a terminal was measured with mlr 6.24.0. Texts
/// here have one character for each byte: <c>\u00ff</c> is the byte <c>FF</c>.
/// </summary>
[TestClass]
public sealed class MillerByteStreamsTests
{
    [TestMethod]
    [DataRow("a=\u00ff\n", "[\n{\n  \"a\": \"\u00ff\"\n}\n]\n", "--idkvp", "--ojson", "cat")]
    [DataRow("a,b\n1,2\n", "a=1\u00ffb=2\n", "--icsv", "--odkvp", "--ofs", @"\xff", "cat")]
    [DataRow("a=1\u00ffb=2\n", "a:1;b:2\n", "--idkvp", "--ifs", @"\xff", "--ofs", ";", "--ops", ":", "cat")]
    [DataRow("a=\u00c3\u00a9\n", "a=\u00e9\n", "utf8-to-latin1")]
    [DataRow("a=\u00e9\n", "a=\u00c3\u00a9\n", "latin1-to-utf8")]
    [DataRow("a=\u00f0\u009f", "a=\u00f0\u009f\n", "cat", DisplayName = "the input ends inside a character")]
    [DataRow("a=\u009b\n", "a=\u009b\n", "cat")]
    [DataRow("{\"a\":\"\\udc80\u00ff\"}\n", "a=\u00ef\u00bf\u00bd\u00ef\u00bf\u00bd\n", "--ijson", "--ocsv", "--implicit-csv-header", "--headerless-csv-output", "put", "-q", "print \"a=\".$a", DisplayName = "JSON gives U+FFFD")]
    public void Run_StreamsWithBytesOutsideUtf8_CarryThem(string input, string expected, params string[] arguments) =>
        Assert.AreEqual((0, expected, string.Empty), RunOnStreams(new FakeMillerSystem(), input, arguments));

    [TestMethod]
    public void Run_StandardError_CarriesTheBytes() =>
        Assert.AreEqual((0, string.Empty, "\u00ff\n"), RunOnStreams(new FakeMillerSystem(), "a=\u00ff\n", "put", "-q", "eprint $a"));

    /// <summary>A terminal that is not in UTF-8 obeys 9B as it does ESC [ (ADR-0415).</summary>
    [TestMethod]
    [DataRow("a=\\x9b2J\n", "cat")]
    [DataRow("a=\u009b2J\n", "--pass-terminal-escapes", "cat")]
    public void Run_ControlByteAtATerminal_IsTextUnlessEscapesPass(string expected, params string[] arguments) =>
        Assert.AreEqual((0, expected, string.Empty), RunOnStreams(new FakeMillerSystem { OutputIsTerminal = true }, "a=\u009b2J\n", ["-M", .. arguments]));

    /// <summary>The .NET API and the MCP server take text, which cannot hold such a byte.</summary>
    [TestMethod]
    public void Run_WriterThatTakesText_GetsTheReplacementCharacter()
    {
        FakeMillerSystem system = new();
        system.Files.InputStreams["x"] = new MemoryStream(Bytes("a=\u00ff\n"));

        Assert.AreEqual((0, "\uFFFD\na=\uFFFD\n", "\uFFFD\n"), FakeMillerSystem.RunWith(system, string.Empty, "--from", "x", "put", "print $a; eprint $a"));
    }

    [TestMethod]
    public void Output_WriterThatTakesText_IsWrittenAndFlushedThrough()
    {
        using StreamWriter given = new(new MemoryStream(), Encoding.Unicode);
        using CancellableCalls calls = new(CancellationToken.None);
        TextWriter output = MillerByteStreams.Output(given, calls);

        output.Write('\udc9b');
        output.Write((string?)null);
        output.Flush();

        Assert.AreEqual(Encoding.Unicode, output.Encoding);
        Assert.AreSequenceEqual(new byte[] { 0xFF, 0xFE, 0xFD, 0xFF }, ((MemoryStream)given.BaseStream).ToArray());
    }

    /// <summary>The second half of U+1F480 is U+DC80, which alone would be the byte 80.</summary>
    [TestMethod]
    public void Output_PairInTwoWritesToAWriterThatTakesText_StaysOneCharacter()
    {
        using StringWriter given = new();
        using CancellableCalls calls = new(CancellationToken.None);
        TextWriter output = MillerByteStreams.Output(given, calls);

        output.Write("\U0001F480".AsSpan());
        output.Write("a\ud83d");
        output.Write("\udc80");
        output.Write('\ud83d');
        output.Write("\udc80b\udc80");
        output.Write('\udc80');

        Assert.AreEqual("\U0001F480a\U0001F480\U0001F480b\uFFFD\uFFFD", given.ToString());
    }

    [TestMethod]
    public void Input_ReaderOfAnotherEncodingOrOfText_IsTheGivenOne()
    {
        using StreamReader utf16 = new(new MemoryStream(), Encoding.Unicode);
        using StringReader text = new("a");

        Assert.AreSame(utf16, MillerByteStreams.Input(utf16));
        Assert.AreSame(text, MillerByteStreams.Input(text));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void RunInPlace_FileWithBytes_GivesEveryByteBack(bool isCompressed)
    {
        byte[] content = Bytes("#\u00e9\na\u00e9,b\n" + string.Concat(Enumerable.Repeat("\u00ff\u00c3\u00a9,\u00f0\u009f\u0098\u0080\u00e2\u0082\n", 5000)));
        string directory = Directory.CreateTempSubdirectory("snip-bytes-").FullName;
        string path = Path.Combine(directory, isCompressed ? "x.csv.gz" : "x.csv");
        try
        {
            File.WriteAllBytes(path, isCompressed ? Gzip(content) : content);
            FakeMillerSystem fake = new();
            MillerCommand command = new(fake.System with { Files = new MillerDiskFiles(windows: true) });
            using StringReader input = new(string.Empty);
            using StringWriter output = new();
            using StringWriter error = new();

            int exitCode = command.Run(new SnipInvocation(["-I", "--csv", "--pass-comments", "cat", path], input, output, error, CancellationToken.None));

            byte[] written = File.ReadAllBytes(path);
            Assert.AreEqual((0, string.Empty, string.Empty), (exitCode, output.ToString(), error.ToString()));
            Assert.AreSequenceEqual(content, isCompressed ? Gunzip(written) : written);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static (int ExitCode, string Output, string Error) RunOnStreams(FakeMillerSystem system, string input, params string[] arguments)
    {
        using MemoryStream output = new();
        using MemoryStream error = new();
        using StreamReader reader = new(new MemoryStream(Bytes(input)), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
        using StreamWriter outputWriter = new(output, new UTF8Encoding(false));
        using StreamWriter errorWriter = new(error, new UTF8Encoding(false));

        int exitCode = new MillerCommand(system.System with { CommandLine = () => string.Empty, IsProcessOutput = _ => false })
            .Run(new SnipInvocation(arguments, reader, outputWriter, errorWriter, CancellationToken.None));
        return (exitCode, Encoding.Latin1.GetString(output.ToArray()), Encoding.Latin1.GetString(error.ToArray()));
    }

    private static byte[] Gzip(byte[] content)
    {
        using MemoryStream packed = new();
        using (GZipStream gzip = new(packed, CompressionLevel.Fastest))
        {
            gzip.Write(content);
        }

        return packed.ToArray();
    }

    private static byte[] Gunzip(byte[] packed)
    {
        using GZipStream gzip = new(new MemoryStream(packed), CompressionMode.Decompress);
        using MemoryStream content = new();
        gzip.CopyTo(content);
        return content.ToArray();
    }

    private static byte[] Bytes(string oneCharacterForEachByte) => Encoding.Latin1.GetBytes(oneCharacterForEachByte);
}
