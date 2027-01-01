using System.IO.Compression;
using System.Text;
using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>Compressed and <c>file://</c> input of <c>snip data</c>. Every expectation is measured with mlr 6.24.0, unless a test says that snip differs.</summary>
[TestClass]
public sealed class MillerInputOpenerTests
{
    private static readonly MillerPrepipe NoPrepipe = new(new FakeMillerSystem(), TextReader.Null);

    private const string Text = "a=1\na=2\n";

    /// <summary>What bzip2 1.0.8 makes of <see cref="Text"/>.</summary>
    private static readonly byte[] Bzip2 = Convert.FromBase64String("QlpoOTFBWSZTWWdLyK4AAANJAAAQMAIgACAAMM0AkBJTGOLuSKcKEgzpeRXA");

    /// <summary>What bzip2 1.0.8 makes of nothing.</summary>
    private static readonly byte[] EmptyBzip2 = [.. "BZh9"u8, 0x17, 0x72, 0x45, 0x38, 0x50, 0x90, 0, 0, 0, 0];

    /// <summary>What Node's zlib makes of <see cref="Text"/> with zstd.</summary>
    private static readonly byte[] Zstd = Convert.FromBase64String("KLUv/SAIQQAAYT0xCmE9Mgo=");

    private static byte[] Gzip(string text)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(text));
        }

        return compressed.ToArray();
    }

    private static byte[] Zlib(string text)
    {
        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(Encoding.UTF8.GetBytes(text));
        }

        return compressed.ToArray();
    }

    /// <summary>Files named for what they hold: a name without an ending holds compressed data that only a flag tells.</summary>
    private static FakeMillerSystem System()
    {
        FakeMillerSystem system = new();
        system.Files.Files["p"] = Text;
        system.Files.Files["folder/p"] = "a=3\n";
        foreach ((string name, byte[] bytes) in new (string, byte[])[]
        {
            ("p.gz", Gzip(Text)), ("p.z", Zlib(Text)), ("p.bz2", Bzip2), ("gzip", Gzip(Text)), ("zlib", Zlib(Text)), ("bzip2", Bzip2),
            ("p.zst", Zstd), ("zstd", Zstd), ("empty.gz", []), ("empty.z", []), ("empty.bz2", []), ("empty.zst", []),
        })
        {
            system.Files.InputStreams[name] = new MemoryStream(bytes);
        }

        return system;
    }

    private static (int ExitCode, string Output, string Error) Run(byte[] input, string name, params string[] arguments)
    {
        FakeMillerSystem system = System();
        system.Files.InputStreams[name] = new MemoryStream(input);
        return FakeMillerSystem.RunWith(system, string.Empty, [.. arguments, name]);
    }

    [TestMethod]
    [DataRow("cat", "p.gz")]
    [DataRow("cat", "p.z")]
    [DataRow("cat", "p.bz2")]
    [DataRow("--gzin", "cat", "gzip")]
    [DataRow("--zin", "cat", "zlib")]
    [DataRow("--bz2in", "cat", "bzip2")]
    [DataRow("cat", "p.zst")]
    [DataRow("--zstdin", "cat", "zstd")]
    [DataRow("join", "-j", "a", "-f", "p.zst", "p")]
    [DataRow("join", "--zstdin", "-j", "a", "-f", "zstd", "p")]
    [DataRow("--gzin", "--zin", "cat", "zlib", DisplayName = "the last flag wins")]
    [DataRow("join", "-j", "a", "-f", "p.gz", "p")]
    [DataRow("join", "-j", "a", "-f", "p.bz2", "p")]
    [DataRow("join", "--gzin", "-j", "a", "-f", "gzip", "p")]
    [DataRow("--gzin", "join", "-j", "a", "-f", "gzip", "p.gz", DisplayName = "a main flag is join's too")]
    [DataRow("cat", "file://p")]
    [DataRow("cat", "file://p.gz")]
    [DataRow("join", "-j", "a", "-f", "file://p", "p")]
    public void Open_CompressedDataOrFileScheme_ReadsItsRecords(params string[] arguments) =>
        Assert.AreEqual((0, Text, string.Empty), FakeMillerSystem.RunWith(System(), string.Empty, arguments));

    [TestMethod]
    [DataRow("--gzin", "p", "mlr: unexpected EOF\n")]
    [DataRow("--gzin", "p.bz2", "mlr: gzip: invalid header\n")]
    [DataRow("--zin", "p", "mlr: zlib: invalid header\n")]
    [DataRow("--ojson", "empty.gz", "mlr: EOF\n")]
    [DataRow("--ojson", "empty.z", "mlr: unexpected EOF\n")]
    public void Open_WrongHeader_IsAnError(string flag, string fileName, string error)
    {
        (int exitCode, _, string actual) = FakeMillerSystem.RunWith(System(), string.Empty, flag, "cat", fileName);

        Assert.AreEqual((1, error), (exitCode, actual));
    }

    [TestMethod]
    public void Open_WrongHeader_ReadsTheOtherFilesAndCountsItNotAsOne()
    {
        FakeMillerSystem system = System();

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "--gzin", "put", "$n=FILENUM", "gzip", "p", "p.gz");

        Assert.AreEqual((1, "a=1,n=1\na=2,n=1\na=1,n=2\na=2,n=2\n", "mlr: unexpected EOF\n"), (exitCode, output, error));
        Assert.IsFalse(system.Files.InputStreams["gzip"].CanRead);
    }

    [TestMethod]
    [DataRow("p")]
    [DataRow("empty.bz2")]
    public void Open_NoBzip2DataForALineFormat_IsNoRecords(string fileName) =>
        Assert.AreEqual((0, string.Empty, string.Empty), FakeMillerSystem.RunWith(System(), string.Empty, "--bz2in", "cat", fileName));

    [TestMethod]
    [DataRow("xx", "unexpected EOF", DisplayName = "neither letter")]
    [DataRow("B", "unexpected EOF")]
    [DataRow("BZh", "unexpected EOF")]
    [DataRow("BZ09", "bzip2 data invalid: non-Huffman entropy encoding")]
    [DataRow("BZh0", "bzip2 data invalid: invalid compression level")]
    [DataRow("BZh9", "unexpected EOF")]
    public void Open_NoBzip2DataForJson_IsGosError(string data, string error)
    {
        string expected = data == "xx" ? "bzip2 data invalid: bad magic value" : error;

        Assert.AreEqual((1, string.Empty, $"mlr: {expected}\n"), Run(Encoding.ASCII.GetBytes(data), "x.bz2", "--ijson", "--ojsonl", "cat"));
    }

    [TestMethod]
    public void Open_SeveralStreams_ReadsAllButZlibsFirstOnly()
    {
        Assert.AreEqual(Text + Text, Run([.. Gzip(Text), .. Gzip(Text)], "x.gz", "cat").Output);
        Assert.AreEqual(Text + Text, Run([.. Bzip2, .. Bzip2], "x.bz2", "cat").Output);
        Assert.AreEqual(Text, Run([.. Zlib(Text), .. Zlib(Text)], "x.z", "cat").Output);
    }

    [TestMethod]
    public void Open_VeryManyEmptyBzip2Streams_ReadsThemInTurn()
    {
        byte[] streams = [.. Enumerable.Repeat(EmptyBzip2, 5000).SelectMany(stream => stream), .. Bzip2];

        Assert.AreEqual((0, Text, string.Empty), Run(streams, "x.bz2", "cat"));
    }

    [TestMethod]
    public void Open_RubbishAfterTheData_EndsALineFormatWithoutAnError()
    {
        byte[] rubbish = "rubbish that is long"u8.ToArray();

        Assert.AreEqual((0, Text, string.Empty), Run([.. Gzip(Text + "a=3"), .. rubbish], "x.gz", "cat"));
        Assert.AreEqual((0, Text, string.Empty), Run([.. Bzip2, .. rubbish], "x.bz2", "cat"));
        Assert.AreEqual((0, Text + "a=3\n", string.Empty), Run([.. Zlib(Text + "a=3"), .. rubbish], "x.z", "cat"));
    }

    [TestMethod]
    public void Open_DamagedXtab_KeepsTheRecordsAndReportsItWithExitCode0()
    {
        byte[] data = Gzip("a 1\n\na 2\n");
        data[^8] ^= 1;

        Assert.AreEqual((0, Text, "mlr: gzip: invalid checksum\n"), Run(data, "x.gz", "--ixtab", "--odkvp", "cat"));
        Assert.AreEqual((0, Text, string.Empty), Run(Gzip("a 1\n\na 2\n"), "x.gz", "--ixtab", "--odkvp", "cat"));
    }

    [TestMethod]
    public void Open_DamagedJson_IsAnErrorAfterTheRecords()
    {
        byte[] data = Bzip2[..^1];

        Assert.AreEqual((1, string.Empty, "mlr: invalid character 'a' looking for beginning of value\n"), Run(data, "x.bz2", "--ijson", "--ojsonl", "cat"));
        Assert.AreEqual((1, string.Empty, "mlr: gzip: invalid header\n"), Run([.. Gzip("  \n"), .. Bzip2], "x.gz", "--ijson", "--ojsonl", "cat"));
    }

    /// <summary>mlr says which check failed after a colon; snip's decoder does not (KnownDifferences.txt).</summary>
    [TestMethod]
    public void Open_DamagedBzip2Block_SaysThatTheDataIsInvalid()
    {
        byte[] data = [.. Bzip2];

        // Where the block starts in its sorted rows, now past its end.
        data[14] = 0x7F;

        Assert.AreEqual((1, string.Empty, "mlr: bzip2 data invalid\n"), Run(data, "x.bz2", "--ijson", "--ojsonl", "cat"));
    }

    /// <summary>mlr writes empty records without end here; snip must end (KnownDifferences.txt).</summary>
    [TestMethod]
    public void Open_CsvCutShortInsideItsGzipData_EndsWithTheRecordsBeforeIt()
    {
        string records = string.Concat(Enumerable.Range(0, 20_000).Select(number => $"{number},{number * 7919L % 1009}\n"));
        byte[] whole = Gzip("a,b\n" + records);

        (int exitCode, string output, string error) = Run(whole[..(whole.Length / 2)], "x.gz", "--icsv", "--ocsv", "--headerless-csv-output", "cat");

        string[] lines = output.TrimEnd('\n').Split('\n');
        Assert.AreEqual((0, string.Empty), (exitCode, error));
        Assert.IsGreaterThan(1000, lines.Length);
        Assert.AreEqual("0,0", lines[0]);
        Assert.StartsWith(string.Join('\n', lines[..^1]) + "\n", records);
    }

    [TestMethod]
    public void Open_FileScheme_IsThePathAfterItAsWritten()
    {
        foreach ((string name, string path) in new[]
        {
            ("file://folder/../p", "folder/../p"), ("file://%70", "%70"), ("file://folder/p", "folder/p"), ("file:///p", "/p"),
            ("file://file://p", "file://p"), ("FILE://p", "FILE://p"), ("file:p", "file:p"), ("file://p?x#y", "p?x#y"), ("file://", string.Empty),
        })
        {
            FakeMillerSystem system = System();

            (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "cat", name);

            Assert.AreEqual(path, system.Files.OpenedInputs.Single());
            Assert.AreEqual(
                path == "folder/p" ? (0, "a=3\n", string.Empty) : (1, string.Empty, $"mlr: open {path}: The system cannot find the file specified.\n"),
                (exitCode, output, error));
        }
    }

    [TestMethod]
    public void Open_FileScheme_StaysInFilename() =>
        Assert.AreEqual((0, "file://p\n", string.Empty), FakeMillerSystem.RunWith(System(), string.Empty, "put", "-q", "end{print FILENAME}", "file://p"));

    [TestMethod]
    [DataRow("cat", "p", "http://example.com/p")]
    [DataRow("cat", "https://example.com/p.gz")]
    public void Open_NetworkInput_IsRefusedBeforeAnythingIsOpened(params string[] arguments)
    {
        FakeMillerSystem system = System();

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((2, string.Empty), (exitCode, output));
        Assert.IsEmpty(system.Files.OpenedInputs);
    }

    [TestMethod]
    [DataRow("http://example.com/p")]
    [DataRow("https://example.com/p")]
    public void Open_NetworkInput_IsRefusedByDesignInJoinToo(string address)
    {
        string expected = $"snip data: reading {address} is not supported, by design: Snip never touches the network.\n";
        FakeMillerSystem system = System();

        Assert.AreEqual((2, string.Empty, expected), FakeMillerSystem.RunWith(system, string.Empty, "cat", address));
        Assert.AreEqual((2, string.Empty, expected), FakeMillerSystem.RunWith(system, string.Empty, "join", "-j", "a", "-f", address, "p"));
        Assert.DoesNotContain(address, system.Files.OpenedInputs);
    }

    [TestMethod]
    public void Open_ZstdFrames_ReadsEveryOne() => Assert.AreEqual((0, Text + Text, string.Empty), Run([.. Zstd, .. Zstd], "x.zst", "cat"));

    /// <summary>Unlike gzip and zlib data, no zstd data at all is no error, for JSON too.</summary>
    [TestMethod]
    public void Open_EmptyZstdInputForJson_IsNoRecords() =>
        Assert.AreEqual((0, string.Empty, string.Empty), FakeMillerSystem.RunWith(System(), string.Empty, "--ijson", "--ojsonl", "cat", "empty.zst"));

    /// <summary>The frames are given as the bytes after the magic number, but for the first.</summary>
    [TestMethod]
    [DataRow(null, "invalid input: magic number mismatch")]
    [DataRow(new byte[] { 0x20, 8, 0x41, 0, 0, (byte)'a' }, "unexpected EOF")]
    [DataRow(new byte[] { 0x28 }, "reserved bit set on frame header")]
    [DataRow(new byte[] { 0x21, 7, 8 }, "unknown dictionary")]
    [DataRow(new byte[] { 0x00, 0x99 }, "window size exceeded")]
    [DataRow(new byte[] { 0x20, 8, 0x07, 0, 0 }, "invalid input: reserved block type encountered")]
    [DataRow(new byte[] { 0x24, 0, 0x01, 0, 0, 1, 2, 3, 4 }, "CRC check failed")]
    [DataRow(new byte[] { 0x20, 0, 0x09, 0, 0, (byte)'1' }, "frame size exceeded")]
    [DataRow(new byte[] { 0x20, 1, 0x01, 0, 0 }, "frame size does not match size on stream")]
    [DataRow(new byte[] { 0x20, 8, 0x05, 0, 0 }, "corrupted input")]
    public void Open_DamagedZstdDataForJson_IsKlauspostsError(byte[]? afterMagic, string error)
    {
        byte[] data = afterMagic is null ? "a=1\n"u8.ToArray() : [0x28, 0xB5, 0x2F, 0xFD, .. afterMagic];

        (int exitCode, string output, string actual) = Run(data, "x.zst", "--ijson", "--ojsonl", "cat");

        Assert.AreEqual((1, string.Empty, $"mlr: {error}\n"), (exitCode, output, actual));
    }

    [TestMethod]
    public void Open_RubbishAfterAZstdFrame_EndsALineFormatWithoutAnError() =>
        Assert.AreEqual((0, Text, string.Empty), Run([.. Zstd, .. "rubbish that is long"u8], "x.zst", "cat"));

    [TestMethod]
    public void OpenStandardInput_ZstdFlag_DecompressesItsBytes()
    {
        using StreamReader standardInput = new(new MemoryStream(Zstd));
        MillerInputOpener opener = new(new FakeMillerFiles(), TextWriter.Null, NoPrepipe);

        using TextReader text = opener.OpenStandardInput(standardInput, new MillerReaderOptions { FileInputEncoding = MillerFileInputEncoding.Zstd });

        Assert.AreEqual(Text, text.ReadToEnd());
    }

    [TestMethod]
    [DataRow("-n", "put", "end{print 1}", "p.zst")]
    [DataRow("--gzin", "-n", "put", "end{print 1}", "http://example.com/p")]
    [DataRow("--igen", "--gen-stop", "1", "put", "-q", "end{print 1}", "p.zst")]
    public void Open_InputThatIsNotRead_IsNotRefused(params string[] arguments) =>
        Assert.AreEqual((0, "1\n", string.Empty), FakeMillerSystem.RunWith(System(), string.Empty, arguments));

    [TestMethod]
    public void OpenStandardInput_Flag_DecompressesItsBytesAndLeavesItOpen()
    {
        MemoryStream bytes = new(Gzip(Text));
        using StreamReader standardInput = new(bytes);
        MillerInputOpener opener = new(new FakeMillerFiles(), TextWriter.Null, NoPrepipe);

        using (TextReader text = opener.OpenStandardInput(standardInput, new MillerReaderOptions { FileInputEncoding = MillerFileInputEncoding.Gzip }))
        {
            Assert.AreEqual(Text, text.ReadToEnd());
        }

        Assert.IsTrue(bytes.CanRead);
    }

    [TestMethod]
    public void OpenStandardInput_NoFlag_IsNeverDecompressed()
    {
        using StringReader standardInput = new(Text);

        Assert.AreSame(standardInput, new MillerInputOpener(new FakeMillerFiles(), TextWriter.Null, NoPrepipe).OpenStandardInput(standardInput, new MillerReaderOptions()));
    }

    [TestMethod]
    public void OpenStandardInput_NotCompressed_IsAnErrorAndNoInput() =>
        Assert.AreEqual((1, "0\n", "mlr: unexpected EOF\n"), FakeMillerSystem.RunWith(new FakeMillerSystem(), Text, "--gzin", "put", "-q", "end{print FILENUM}"));

    /// <summary>A record is found, a run stops at an error, or a header is wrong: whatever ends the reading, the file is closed.</summary>
    [TestMethod]
    [DataRow("head", "-n", "1", "p.gz")]
    [DataRow("put", "$b=asserting_string($a)", "p.gz")]
    [DataRow("--zin", "cat", "p.gz")]
    [DataRow("join", "-j", "a", "-f", "p.gz", "then", "put", "$b=asserting_string($a)", "p")]
    [DataRow("--ijson", "join", "-j", "a", "-f", "p.gz", "in.csv")]
    public void Open_HoweverTheRunEnds_TheFileIsClosed(params string[] arguments)
    {
        FakeMillerSystem system = System();

        FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.IsFalse(system.Files.InputStreams["p.gz"].CanRead);
    }

    /// <summary>More than 1 GiB of text in members of 64 KiB, of which the stream gives one at a time.</summary>
    [TestMethod]
    [DataRow(".gz")]
    [DataRow(".bz2")]
    public void Open_MoreThanAGibibyte_IsDecompressedOnlyAsFarAsItIsRead(string suffix)
    {
        byte[] member = suffix == ".gz" ? Gzip(string.Concat(Enumerable.Repeat("a=1\n", 16 * 1024))) : Bzip2;
        int textLength = suffix == ".gz" ? 64 * 1024 : Text.Length;
        using RepeatingStream endless = new(member, (1024L * 1024 * 1024 / textLength) + 1);
        FakeMillerFiles files = new();
        files.InputStreams["x" + suffix] = endless;
        MillerOptions options = new();

        using TextReader input = new MillerInputOpener(files, TextWriter.Null, NoPrepipe).Open("x" + suffix, options.Reader);
        Records.MillerMap first = MillerRecordReaders.Read(MillerRecordReaders.Create(options, new Formats.Json.JsonListInput(), null, "x"), input, TextWriter.Null, "x").First();

        Assert.AreEqual("1", first.Get("a").OutputText);
        Assert.IsLessThanOrEqualTo(1024L * 1024, endless.Given * textLength);
    }

    /// <summary>Gives the same bytes again and again, once for each read.</summary>
    private sealed class RepeatingStream(byte[] bytes, long times) : MemoryStream
    {
        public long Given { get; private set; }

        public override int Read(Span<byte> buffer)
        {
            if (this.Given == times)
            {
                return 0;
            }

            this.Given++;
            bytes.CopyTo(buffer);
            return bytes.Length;
        }
    }
}
