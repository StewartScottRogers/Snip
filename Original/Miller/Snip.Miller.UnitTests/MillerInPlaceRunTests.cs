using System.IO.Compression;
using System.Text;
using Snip.Command.Abstractions;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.VerbWiring;
using Snip.SideEffects;

namespace Snip.Miller;

/// <summary>
/// <c>-I</c> on real files in a temporary directory: what each file becomes, and that a run that fails in any way leaves the file's bytes and
/// no other file. Failures of the disk come from <see cref="FakeMillerFiles"/>.
/// </summary>
[TestClass]
public sealed class MillerInPlaceRunTests
{
    private const string NotUtf8 = "holds bytes that are not UTF-8, which JSON input cannot keep\n";

    private string directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory() => this.directory = Directory.CreateTempSubdirectory("snip-miller-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(this.directory, recursive: true);

    [TestMethod]
    public void Run_SeveralFiles_AreEachARunOfTheirOwn()
    {
        string x = this.Write("x.csv", "a\n1\n2\n");
        string y = this.Write("y.csv", "a\n3\n4\n");

        (int, string, string) result = this.Run("-I", "--csv", "put", "@s += $a; $s = @s; $n = NR . \":\" . FILENUM", x, y);

        Assert.AreEqual((0, string.Empty, string.Empty), result);
        Assert.AreEqual("a,s,n\n1,1,1:1\n2,3,2:1\n", File.ReadAllText(x));
        Assert.AreEqual("a,s,n\n3,3,1:1\n4,7,2:1\n", File.ReadAllText(y));
        this.AssertOnlyFiles(x, y);
    }

    [TestMethod]
    public void Run_FileNamedTwice_IsRewrittenTwice()
    {
        string x = this.Write("x.csv", "a\n1\n");

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--csv", "put", "$a += 1", x, x));

        Assert.AreEqual("a\n3\n", File.ReadAllText(x));
    }

    /// <summary>mlr prints the tree once before the files and once for each (measured).</summary>
    [TestMethod]
    public void Run_TextForStandardOutputAndText_GoWhereMlrSendsThem()
    {
        string x = this.Write("x.csv", "a\n1\n");

        (int exitCode, string output, string error) = this.Run("-I", "--csv", "put", "-v", "print \"p\"; tee > stdout, $*", x);

        Assert.AreEqual((0, string.Empty), (exitCode, error));
        Assert.HasCount(3, output.Split("DSL EXPRESSION:"));
        StringAssert.EndsWith(output, "\na\n1\n");
        Assert.AreEqual("p\na\n1\n", File.ReadAllText(x));
    }

    [TestMethod]
    public void Run_NoRecords_LeavesAnEmptyFile()
    {
        string x = this.Write("x.csv", "a\n1\n");

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--csv", "nothing", x));

        Assert.AreEqual(string.Empty, File.ReadAllText(x));
    }

    /// <summary>At a terminal control characters are shown as text; in a file they are data.</summary>
    [TestMethod]
    public void Run_AtATerminal_KeepsControlCharacters()
    {
        string x = this.Write("x.csv", "a\n\u001B[1m\n");

        Assert.AreEqual(0, this.RunIn(new FakeMillerSystem { OutputIsTerminal = true }, "-I", "--csv", "cat", x).ExitCode);

        Assert.AreEqual("a\n\u001B[1m\n", File.ReadAllText(x));
    }

    [TestMethod]
    public void Run_TeeInTheChain_WritesItsFileAndTheRecords()
    {
        string x = this.Write("x.csv", "a\n1\n");
        string copy = Path.Combine(this.directory, "copy.csv");

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--csv", "tee", copy, "then", "put", "$a = 2", x));

        Assert.AreEqual(("a\n1\n", "a\n2\n"), (File.ReadAllText(copy), File.ReadAllText(x)));
    }

    [TestMethod]
    public void Run_ProgramOnlyParsed_ChangesNothing()
    {
        string x = this.Write("x.csv", "a\n1\n");

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--csv", "put", "-X", "$a = 2", x));

        Assert.AreEqual("a\n1\n", File.ReadAllText(x));
    }

    [TestMethod]
    [DataRow("a,b\n1,2\n3\n4,5,6\n", new[] { "--csv", "cat" }, DisplayName = "data error")]
    [DataRow("[{\"a\":1},", new[] { "--json", "cat" }, DisplayName = "input cut short")]
    [DataRow("a\n1\n", new[] { "--csv", "put", "$b =" }, DisplayName = "program that does not parse")]
    [DataRow("a\n1\nx\n", new[] { "--csv", "put", "$b = asserting_int($a)" }, DisplayName = "failed assertion")]
    [DataRow("a\n1\n", new[] { "--csv", "join", "-j", "a", "-f", "nosuch/left.csv" }, DisplayName = "missing left file")]
    [DataRow("a\n1\n", new[] { "--csv", "--gzin", "cat" }, DisplayName = "not gzip data")]
    [DataRow("a\n1\n", new[] { "--csv", "--bz2in", "cat" }, DisplayName = "bzip2")]
    [DataRow("a\n1\n", new[] { "--csv", "--prepipe", "cat", "cat" }, DisplayName = "prepipe")]
    public void Run_RunThatFails_KeepsTheFileAndLeavesNoOther(string text, string[] arguments)
    {
        string x = this.Write("x.csv", text);

        (int exitCode, string output, string error) = this.Run(["-I", .. arguments, x]);

        Assert.AreEqual((1, string.Empty), (exitCode, output));
        StringAssert.StartsWith(error, "mlr: ");
        Assert.AreEqual(text, File.ReadAllText(x));
        this.AssertOnlyFiles(x);
    }

    /// <summary>mlr empties the file before it reads it.</summary>
    [TestMethod]
    [DataRow("tee", "{0}")]
    [DataRow("tee", "-a", "{0}")]
    [DataRow("put", "-q", "tee > FILENAME, $*")]
    public void Run_VerbThatWritesTheFileItself_KeepsTheFileAndFails(params string[] verb)
    {
        string x = this.Write("x.csv", "a\n1\n");
        string y = this.Write("y.csv", "a\n1\n");

        (int exitCode, string output, string error) = this.Run(["-I", "--csv", .. verb.Select(argument => argument.Replace("{0}", x, StringComparison.Ordinal)), x, y]);

        Assert.AreEqual((1, string.Empty), (exitCode, output));
        StringAssert.Contains(error, $"open {x}: -I is rewriting this file\n");
        Assert.AreEqual(("a\n1\n", "a\n1\n"), (File.ReadAllText(x), File.ReadAllText(y)));
        this.AssertOnlyFiles(x, y);
    }

    [TestMethod]
    public void Run_FileThatFailsAmongOthers_StopsThereWithTheEarlierOnesRewritten()
    {
        string x = this.Write("x.csv", "a\n1\n");
        string y = this.Write("y.csv", "a\n1\n");

        (int exitCode, _, string error) = this.Run("-I", "--csv", "put", "$a = 2", x, this.directory, y);

        Assert.AreEqual((1, $"mlr: read {this.directory}: Incorrect function.\n"), (exitCode, error));
        Assert.AreEqual(("a\n2\n", "a\n1\n"), (File.ReadAllText(x), File.ReadAllText(y)));
        this.AssertOnlyFiles(x, y);
    }

    [TestMethod]
    [DataRow("http://x.csv", "http://, https://, and file:// URLs are not updateable in place")]
    [DataRow("https://x.csv", "http://, https://, and file:// URLs are not updateable in place")]
    [DataRow("file://x.csv", "http://, https://, and file:// URLs are not updateable in place")]
    [DataRow("x.csv.bz2", "bzip2 is not currently supported for in-place mode")]
    [DataRow("x.csv.zst", "zstd is not currently supported for in-place mode")]
    public void Run_NameThatCannotBeRewritten_IsRefused(string name, string message)
    {
        FakeMillerSystem system = new();
        system.Files.Files[name] = "a\n1\n";

        Assert.AreEqual((1, string.Empty, $"mlr: {message}\n"), FakeMillerSystem.RunWith(system, string.Empty, "-I", "--csv", "nothing", name));

        Assert.AreEqual("a\n1\n", system.Files.Files[name]);
        Assert.IsEmpty(system.Files.OpenReplacements);
    }

    /// <summary>mlr looks whether the file is there before it looks at its name. The files before it are rewritten, those after it are not.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("http://127.0.0.1/snip-nosuch.csv")]
    [DataRow("https://snip-nosuch.csv")]
    [DataRow("file://snip-nosuch.csv")]
    public void Run_MissingFileNamedLikeAUrlOutsideWindows_IsMissing(string name) =>
        this.AssertStopsAt(name, $"stat {name}: no such file or directory");

    /// <summary>On Windows no file can have such a name, which is not the same as a missing file.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("http://127.0.0.1/snip-nosuch.csv")]
    [DataRow("https://snip-nosuch.csv")]
    [DataRow("file://snip-nosuch.csv")]
    public void Run_NameLikeAUrlOnWindows_IsRefusedAsAUrl(string name) =>
        this.AssertStopsAt(name, "http://, https://, and file:// URLs are not updateable in place");

    [TestMethod]
    public void Run_FileNamedLikeAUrlThatIsNotFound_GivesThatMessageAndNotTheUrlOne()
    {
        (int, string, string) result = FakeMillerSystem.Run("-I", "--csv", "nothing", "file://x.csv");

        Assert.AreEqual((1, string.Empty, "mlr: GetFileAttributesEx file://x.csv: The system cannot find the file specified.\n"), result);
    }

    /// <summary>mlr's JSON reader gives U+FFFD for such a byte, so mlr loses it from the file: snip does not (ADR-0420).</summary>
    [TestMethod]
    [DataRow("{\"a\":\"\u00e9\"}\n", DisplayName = "in the text")]
    [DataRow("{\"a\":1}\n\u00e9", DisplayName = "at the end")]
    public void Run_JsonWithBytesThatAreNotUtf8_KeepsItsBytesAndFails(string bytesAsLatin1)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(bytesAsLatin1);
        string x = Path.Combine(this.directory, "x.json");
        File.WriteAllBytes(x, bytes);

        foreach (string verb in new[] { "cat", "nothing" })
        {
            Assert.AreEqual((1, string.Empty, $"mlr: {x} {NotUtf8}"), this.Run("-I", "--json", verb, x));
        }

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(x));
        this.AssertOnlyFiles(x);
    }

    [TestMethod]
    [DataRow("--csv", "a\u00e9,b\n\u00ff,\u00e2\u0082\n")]
    [DataRow("--csvlite", "a\u00e9,b\n\u00ff,\u00e2\u0082\n")]
    [DataRow("--tsv", "a\u00e9\tb\n\u00ff\t\u00e2\u0082\n")]
    [DataRow("--dkvp", "a\u00e9=\u00ff,b=\u00e2\u0082\n")]
    [DataRow("--nidx", "\u00e9 \u00ff \u00e2\u0082\n")]
    [DataRow("--xtab", "a\u00e9 \u00ff\nb  \u00e2\u0082\n")]
    [DataRow("--pprint", "a\u00e9 b\n\u00ff  \u00e2\u0082\n")]
    [DataRow("--markdown", "| a\u00e9 | b |\n| --- | --- |\n| \u00ff | \u00e2\u0082 |\n")]
    public void Run_BytesThatAreNotUtf8_ComeBackInEveryFormatThatKeepsThem(string format, string bytesAsLatin1)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(bytesAsLatin1);
        string x = Path.Combine(this.directory, "x");
        File.WriteAllBytes(x, bytes);

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", format, "cat", x));

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(x));
        this.AssertOnlyFiles(x);
    }

    [TestMethod]
    [DataRow("--ofs", ";", "a;b\n1;2\n", DisplayName = "separator")]
    [DataRow("--ofs", @"\xff", "a\u00ffb\n1\u00ff2\n", DisplayName = "separator that is a byte")]
    public void Run_SeparatorThatIsAByte_SplitsAndJoins(string option, string separator, string expected)
    {
        string x = Path.Combine(this.directory, "x.csv");
        File.WriteAllBytes(x, Encoding.Latin1.GetBytes("a\u00e9b\n1\u00e92\n"));

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--csvlite", "--ifs", @"\xe9", option, separator, "cat", x));

        CollectionAssert.AreEqual(Encoding.Latin1.GetBytes(expected), File.ReadAllBytes(x));
    }

    [TestMethod]
    public void Run_LeftFileInLatin1_GivesItsBytesToTheFile()
    {
        string left = Path.Combine(this.directory, "left.csv");
        File.WriteAllBytes(left, Encoding.Latin1.GetBytes("a,b\n1,\u00e9\n"));
        string x = this.Write("x.csv", "a\n1\n");

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--csv", "join", "-j", "a", "-f", left, x));

        Assert.AreEqual("a,b\n1,\u00e9\n", Encoding.Latin1.GetString(File.ReadAllBytes(x)));
    }

    /// <summary>A character may lie across two reads of the file.</summary>
    [TestMethod]
    public void Run_LongUtf8Text_IsKept()
    {
        string text = "a\nx" + string.Concat(Enumerable.Repeat("\u00E9\U0001F600", 50_000)) + "\n";
        string x = this.Write("x.csv", text);

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--csv", "cat", x));

        Assert.AreEqual(text, File.ReadAllText(x));
    }

    /// <summary>The CSV reader takes an input that fails as it is read for one that has ended, which would lose the rest of the file.</summary>
    [TestMethod]
    [DataRow("--csv", "a\n1\n")]
    [DataRow("--dkvp", "a=1\n")]
    [DataRow("--json", "{\"a\":1}\n")]
    public void Run_ReadThatFailsHalfWay_KeepsTheFile(string format, string readable)
    {
        FakeMillerSystem system = new();
        system.Files.InputStreams["in.csv"] = new FailingStream(Encoding.UTF8.GetBytes(readable)) { FailsReading = true };

        Assert.AreEqual((1, string.Empty, "mlr: disk failure\n"), FakeMillerSystem.RunWith(system, string.Empty, "-I", format, "cat", "in.csv"));

        Assert.AreEqual(FakeMillerSystem.InCsv, system.Files.Files["in.csv"]);
        Assert.IsEmpty(system.Files.OpenReplacements);
    }

    [TestMethod]
    [DataRow(1, DisplayName = "at the end")]
    [DataRow(20_000, DisplayName = "during the run")]
    public void Run_WriteThatFailsHalfWay_KeepsTheFile(int recordCount)
    {
        FakeMillerSystem system = new();
        string text = "a\n" + string.Concat(Enumerable.Repeat("123456789\n", recordCount));
        system.Files.Files["in.csv"] = text;
        system.Files.MakeReplacementContent = () => new FailingStream([]) { WritableLength = 5 };

        Assert.AreEqual((1, string.Empty, "mlr: disk full\n"), FakeMillerSystem.RunWith(system, string.Empty, "-I", "--csv", "cat", "in.csv"));

        Assert.AreEqual(text, system.Files.Files["in.csv"]);
        Assert.IsEmpty(system.Files.OpenReplacements);
    }

    [TestMethod]
    public void Run_MoveThatFails_KeepsTheFile()
    {
        FakeMillerSystem system = new();
        system.Files.MoveFailure = "rename t in.csv: Access is denied.";

        Assert.AreEqual((1, string.Empty, "mlr: rename t in.csv: Access is denied.\n"), FakeMillerSystem.RunWith(system, string.Empty, "-I", "--csv", "nothing", "in.csv"));

        Assert.AreEqual(FakeMillerSystem.InCsv, system.Files.Files["in.csv"]);
        Assert.IsEmpty(system.Files.OpenReplacements);
    }

    [TestMethod]
    public void Run_UnexpectedException_KeepsTheFileAndLeavesNoOther()
    {
        string x = this.Write("x.csv", "a\n1\n2\n");
        FakeMillerSystem system = new();
        system.PortedVerbs["cat"] = new BrokenVerb();

        Assert.ThrowsExactly<InvalidOperationException>(() => this.RunIn(system, "-I", "--csv", "cat", x));

        Assert.AreEqual("a\n1\n2\n", File.ReadAllText(x));
        this.AssertOnlyFiles(x);
    }

    [TestMethod]
    public void Run_WhileSideEffectsAreRefused_CreatesAndChangesNothing()
    {
        string x = this.Write("x.csv", "a\n1\n");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        (int, string, string) result = this.Run("-I", "--csv", "tee", Path.Combine(this.directory, "copy.csv"), "then", "put", "$a = 2", x);

        Assert.AreEqual((1, string.Empty, $"mlr: writing the file '{x}' is not allowed here\n"), result);
        Assert.AreEqual("a\n1\n", File.ReadAllText(x));
        this.AssertOnlyFiles(x);
    }

    [TestMethod]
    [DataRow("x.csv.gz", new[] { "--csv" })]
    [DataRow("x.csv.z", new[] { "--csv" })]
    [DataRow("x.csv", new[] { "--csv", "--gzin" })]
    public void Run_CompressedFile_IsCompressedAgain(string name, string[] flags)
    {
        bool isZlib = name.EndsWith(".z", StringComparison.Ordinal);
        string x = Path.Combine(this.directory, name);
        using (Stream file = File.Create(x))
        using (Stream compressor = isZlib ? new ZLibStream(file, CompressionLevel.Fastest) : new GZipStream(file, CompressionLevel.Fastest))
        {
            compressor.Write("a\n1\n"u8);
        }

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run(["-I", .. flags, "put", "$a = 2", x]));

        using Stream rewritten = File.OpenRead(x);
        using StreamReader text = new(isZlib ? new ZLibStream(rewritten, CompressionMode.Decompress) : new GZipStream(rewritten, CompressionMode.Decompress));
        Assert.AreEqual("a\n2\n", text.ReadToEnd());
    }

    [TestMethod]
    [DataRow("--csv")]
    [DataRow("--ixtab")]
    public void Run_CompressedFileCutShort_KeepsItsBytes(string format)
    {
        string x = Path.Combine(this.directory, "x.csv.gz");
        using MemoryStream compressed = new();
        using (GZipStream compressor = new(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            compressor.Write("a 1\nb 2\n"u8);
        }

        byte[] bytes = compressed.ToArray()[..^6];
        File.WriteAllBytes(x, bytes);

        Assert.AreEqual((1, string.Empty, "mlr: unexpected EOF\n"), this.Run("-I", format, "cat", x));

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(x));
        this.AssertOnlyFiles(x);
    }

    /// <summary>Runs on the real disk in this platform's own words, with a file before and one after the name.</summary>
    private void AssertStopsAt(string name, string message)
    {
        string x = this.Write("x.csv", "a\n1\n");
        string y = this.Write("y.csv", "a\n1\n");
        MillerDiskFiles files = new(OperatingSystem.IsWindows());

        (int, string, string) result = RunOn(files, new FakeMillerSystem(), "-I", "--csv", "put", "$a = 2", x, name, y);

        Assert.AreEqual((1, string.Empty, $"mlr: {message}\n"), result);
        Assert.AreEqual(("a\n2\n", "a\n1\n"), (File.ReadAllText(x), File.ReadAllText(y)));
        this.AssertOnlyFiles(x, y);
    }

    private (int ExitCode, string Output, string Error) Run(params string[] arguments) => this.RunIn(new FakeMillerSystem(), arguments);

    private (int ExitCode, string Output, string Error) RunIn(FakeMillerSystem system, params string[] arguments) => RunOn(new MillerDiskFiles(true), system, arguments);

    private static (int ExitCode, string Output, string Error) RunOn(MillerDiskFiles files, FakeMillerSystem system, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        MillerCommand command = new(system.System with { Files = files }, system.PortedVerbs);
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    private string Write(string name, string text)
    {
        string path = Path.Combine(this.directory, name);
        File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return path;
    }

    private void AssertOnlyFiles(params string[] paths) => CollectionAssert.AreEquivalent(paths, Directory.GetFileSystemEntries(this.directory));

    /// <summary>A stream on a disk that fails: after its content when it is read, or once it holds a number of bytes.</summary>
    private sealed class FailingStream(byte[] content) : MemoryStream
    {
        private int read;

        public bool FailsReading { get; init; }

        public int WritableLength { get; init; }

        // MemoryStream sends reads and writes of spans here in a class made from it.
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (this.read == content.Length && this.FailsReading)
            {
                throw new IOException("disk failure");
            }

            int given = Math.Min(count, content.Length - this.read);
            content.AsSpan(this.read, given).CopyTo(buffer.AsSpan(offset));
            this.read += given;
            return given;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            int room = this.WritableLength - (int)this.Length;
            base.Write(buffer, offset, Math.Min(room, count));
            if (room < count)
            {
                throw new IOException("disk full");
            }
        }
    }

    /// <summary>A verb with a bug that shows at the second record.</summary>
    private sealed class BrokenVerb : IMillerVerb, IRecordTransformer
    {
        private int recordCount;

        public string Name => "cat";

        public string Usage => string.Empty;

        public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, IMillerFiles files) => MillerVerbAnswer.Ran(verbIndex + 1, null);

        public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams) => MillerVerbAnswer.Ran(1, this);

        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
        {
            this.recordCount++;
            if (this.recordCount == 2)
            {
                throw new InvalidOperationException("a bug");
            }

            sink.Emit(record);
        }

        public void EndOfStream(RecordContext context, IRecordSink sink)
        {
        }
    }
}
