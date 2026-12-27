using System.Text;
using Snip.Globset;

namespace Snip.Ripgrep.Searcher.Preprocessing;

[TestClass]
public sealed class PreprocessedInputOpenerTests
{
    private static readonly ExecutableResolver AsGiven = new(isWindows: false, searchPath: null, isFile: _ => false);

    private static PreprocessedInputOpener Opener(PreprocessingOptions options, FakeChildProcessStarter starter, ExecutableResolver? resolver = null, byte[]? fileBytes = null, List<PreprocessingDebugMessage>? messages = null) =>
        new(options, resolver ?? AsGiven, starter, _ => new MemoryStream(fileBytes ?? "plain text"u8.ToArray()), messages is null ? null : messages.Add);

    private static string ReadAll(Stream stream)
    {
        using StreamReader reader = new(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    [TestMethod]
    public void Open_Preprocessor_RunsItWithThePathAsArgumentAndTheFileAsStandardInput()
    {
        FakeChildProcessStarter starter = new() { Output = "converted\n" };
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "pre" }, starter);

        using ChildProcessInput? input = opener.Open("a.txt");

        Assert.IsNotNull(input);
        Assert.AreEqual("converted\n", ReadAll(input));
        Assert.AreEqual(new ChildProcessCommand("pre", ["a.txt"], "a.txt").ToRustDebugString(), starter.Started.Single().ToRustDebugString());
        Assert.AreEqual("a.txt", starter.Started.Single().StandardInputPath);
    }

    [TestMethod]
    public void Open_PreprocessorAndAPathToReadBy_GivesTheProgramThePathAndTheFileReadByTheOther()
    {
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "pre" }, starter);

        using ChildProcessInput? input = opener.Open("l/../a.txt", "/real/a.txt");

        Assert.AreEqual(new ChildProcessCommand("pre", ["l/../a.txt"], "/real/a.txt").ToRustDebugString(), starter.Started.Single().ToRustDebugString());
        Assert.AreEqual("/real/a.txt", starter.Started.Single().StandardInputPath);
    }

    [TestMethod]
    [DataRow("*.foo", "d.foo", true)]
    [DataRow("*.foo", "a.txt", false)]
    [DataRow("*.foo", "sub/deep/d.foo", true)]
    [DataRow("!*.foo", "d.foo", false)]
    [DataRow("!*.foo", "a.txt", true)]
    [DataRow("*.foo,!b.foo", "b.foo", false)]
    [DataRow("*.foo,!b.foo", "c.foo", true)]
    [DataRow("!b.foo,*.foo", "b.foo", true)]
    [DataRow("/top.foo", "./top.foo", true)]
    [DataRow("/top.foo", "sub/top.foo", false)]
    [DataRow("/", "n", true)]
    [DataRow("/", "d/m", true)]
    [DataRow("!", "n", true)]
    [DataRow("!", "d/m", true)]
    [DataRow("!/", "n", true)]
    [DataRow("//", "n", false)]
    [DataRow("//", "d/m", false)]
    [DataRow("/,n", "n", true)]
    [DataRow("/,n", "d/m", false)]
    [DataRow("/,!n", "n", false)]
    [DataRow("/,!n", "d/m", true)]
    [DataRow("d/m", "d/m", true)]
    [DataRow("d[/]m", "d/m", false)]
    [DataRow("d[!a]m", "d/m", false)]
    public void Open_PreprocessorGlobs_DecideWhichFilesThePreprocessorRunsOn(string globs, string path, bool preprocessed)
    {
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "pre", PreprocessorGlobs = globs.Split(',') }, starter);

        using ChildProcessInput? input = opener.Open(path);

        Assert.AreEqual(preprocessed, input is not null);
        Assert.HasCount(preprocessed ? 1 : 0, starter.Started);
    }

    [TestMethod]
    public void Open_PreprocessorGlob_MatchesAPathUnderTheWorkingDirectoryRelativeToIt()
    {
        string root = Path.Combine(Path.GetTempPath(), "root");
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "pre", PreprocessorGlobs = ["/top.foo"], WorkingDirectory = root }, starter);

        using ChildProcessInput? input = opener.Open(Path.Combine(root, "top.foo"));

        Assert.IsNotNull(input);
    }

    [TestMethod]
    public void Constructor_InvalidPreprocessorGlob_Throws()
    {
        Assert.ThrowsExactly<GlobSyntaxException>(() => Opener(new PreprocessingOptions { Preprocessor = "pre", PreprocessorGlobs = ["{a"] }, new FakeChildProcessStarter()));
    }

    [TestMethod]
    public void Open_PreprocessorAndSearchZip_PreprocessorWins()
    {
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "pre", SearchZip = true }, starter);

        using ChildProcessInput? input = opener.Open("b.gz");

        Assert.AreEqual("pre", starter.Started.Single().Program);
    }

    [TestMethod]
    public void Open_FileThePreprocessorGlobsExclude_IsDecompressedUnderSearchZip()
    {
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "pre", PreprocessorGlobs = ["*.txt"], SearchZip = true }, starter);

        using ChildProcessInput? input = opener.Open("b.gz");

        Assert.AreEqual("gzip", starter.Started.Single().Program);
    }

    [TestMethod]
    [DataRow("a.gz", "\"gzip\" \"-d\" \"-c\" \"--\" \"a.gz\"")]
    [DataRow("a.tgz", "\"gzip\" \"-d\" \"-c\" \"--\" \"a.tgz\"")]
    [DataRow("a.bz2", "\"bzip2\" \"-d\" \"-c\" \"--\" \"a.bz2\"")]
    [DataRow("a.tbz2", "\"bzip2\" \"-d\" \"-c\" \"--\" \"a.tbz2\"")]
    [DataRow("a.xz", "\"xz\" \"-d\" \"-c\" \"--\" \"a.xz\"")]
    [DataRow("a.txz", "\"xz\" \"-d\" \"-c\" \"--\" \"a.txz\"")]
    [DataRow("a.lz4", "\"lz4\" \"-d\" \"-c\" \"--\" \"a.lz4\"")]
    [DataRow("a.lzma", "\"xz\" \"--format=lzma\" \"-d\" \"-c\" \"--\" \"a.lzma\"")]
    [DataRow("a.br", "\"brotli\" \"-d\" \"-c\" \"--\" \"a.br\"")]
    [DataRow("a.zst", "\"zstd\" \"-q\" \"-d\" \"-c\" \"--\" \"a.zst\"")]
    [DataRow("dir/a.zstd", "\"zstd\" \"-q\" \"-d\" \"-c\" \"--\" \"dir/a.zstd\"")]
    [DataRow("a.Z", "\"uncompress\" \"-c\" \"--\" \"a.Z\"")]
    public void Open_SearchZip_ChoosesTheDecompressorByExtension(string path, string expected)
    {
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { SearchZip = true }, starter);

        using ChildProcessInput? input = opener.Open(path);

        Assert.IsNotNull(input);
        Assert.AreEqual(expected, starter.Started.Single().ToRustDebugString());
        Assert.IsNull(starter.Started.Single().StandardInputPath);
    }

    [TestMethod]
    [DataRow(new byte[] { 0x1F, 0x8B, 0x08 }, "gzip")]
    [DataRow(new byte[] { 0x28, 0xB5, 0x2F, 0xFD, 0, 0, 0, 0, 1 }, "zstd")]
    [DataRow(new byte[] { 0xFD, (byte)'7', (byte)'z', (byte)'X', (byte)'Z', 0x00 }, "xz")]
    public void Open_SearchZipWithNoMatchingExtension_ChoosesTheDecompressorByMagicNumber(byte[] header, string program)
    {
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { SearchZip = true }, starter, fileBytes: header);

        using ChildProcessInput? input = opener.Open("data.bin");

        Assert.AreEqual(program, starter.Started.Single().Program);
    }

    [TestMethod]
    public void Open_SearchZipWithNoExtensionOrMagicNumber_SearchesTheFileAsItIs()
    {
        FakeChildProcessStarter starter = new();
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { SearchZip = true }, starter);

        Assert.IsNull(opener.Open("a.txt"));
        Assert.IsEmpty(starter.Started);
    }

    [TestMethod]
    public void Open_NeitherOption_SearchesTheFileAsItIsWithoutOpeningIt()
    {
        PreprocessedInputOpener opener = new(new PreprocessingOptions(), AsGiven, new FakeChildProcessStarter(), _ => throw new InvalidOperationException("opened"));

        Assert.IsNull(opener.Open("a.gz"));
    }

    [TestMethod]
    public void Open_SearchZipWhenNoMagicRuleIsLeft_DoesNotOpenTheFile()
    {
        string bin = Path.Combine(Path.GetTempPath(), "bin");
        ExecutableResolver onlyBrotli = new(isWindows: true, bin, path => path == Path.Join(bin, "brotli.exe"));
        PreprocessedInputOpener opener = new(new PreprocessingOptions { SearchZip = true }, onlyBrotli, new FakeChildProcessStarter(), _ => throw new InvalidOperationException("opened"));

        Assert.IsNull(opener.Open("a.txt"));
    }

    [TestMethod]
    public void Constructor_DecompressorNotOnPathOnWindows_IsLeftOutWithADebugMessage()
    {
        string bin = Path.Combine(Path.GetTempPath(), "bin");
        ExecutableResolver noGzip = new(isWindows: true, bin, path => !path.EndsWith("gzip", StringComparison.Ordinal) && !path.Contains("gzip.", StringComparison.Ordinal));
        FakeChildProcessStarter starter = new();
        List<PreprocessingDebugMessage> messages = [];
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { SearchZip = true }, starter, noGzip, fileBytes: [0x1F, 0x8B], messages);

        Assert.IsNull(opener.Open("b.gz"));
        Assert.IsEmpty(starter.Started);
        PreprocessingDebugMessage missing = new(615, "gzip: could not find executable in PATH");
        CollectionAssert.AreEqual(new[] { missing, missing }, messages);
        using ChildProcessInput? xz = opener.Open("c.xz");
        Assert.AreEqual(Path.Join(bin, "xz"), starter.Started.Single().Program);
    }

    [TestMethod]
    [DataRow("b.gz", 259)]
    [DataRow("b.txt", 306)]
    public void Open_DecompressorThatCannotStart_SearchesTheFileAsItIsWithADebugMessage(string file, int sourceLine)
    {
        FakeChildProcessStarter starter = new();
        starter.Unstartable.Add("gzip");
        List<PreprocessingDebugMessage> messages = [];
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { SearchZip = true }, starter, fileBytes: [0x1F, 0x8B], messages: messages);

        Assert.IsNull(opener.Open(file));
        Assert.AreEqual(
            new PreprocessingDebugMessage(sourceLine, $"{file}: error spawning command '\"gzip\" \"-d\" \"-c\" \"--\" \"{file}\"': No such file or directory (os error 2) (falling back to uncompressed reader)"),
            messages.Single());
    }

    [TestMethod]
    public void Open_DecompressorThatIsNotStarted_ThrowsInsteadOfSearchingTheCompressedBytes()
    {
        FakeChildProcessStarter starter = new() { Refusal = new ChildProcessStartException("why") { IsAlwaysAnError = true } };
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { SearchZip = true }, starter);

        ChildProcessFailedException error = Assert.ThrowsExactly<ChildProcessFailedException>(() => opener.Open("b.gz"));

        Assert.AreEqual("decompression command could not start: '\"gzip\" \"-d\" \"-c\" \"--\" \"b.gz\"': why", error.Message);
    }

    [TestMethod]
    public void Constructor_PreprocessorNotOnPathOnWindows_ThrowsRipgrepsMessage()
    {
        // Measured: rg 16.0.0 --pre nosuchprog hello a.txt on Windows prints "rg: nosuchprog: could not find executable in PATH" and exits 2.
        ExecutableResolver windows = new(isWindows: true, Path.GetTempPath(), _ => false);

        ExecutableResolutionException error = Assert.ThrowsExactly<ExecutableResolutionException>(() => Opener(new PreprocessingOptions { Preprocessor = "nosuchprog" }, new FakeChildProcessStarter(), windows));

        Assert.AreEqual("nosuchprog: could not find executable in PATH", error.Message);
        Assert.AreEqual(2, PreprocessedInputOpener.FailureExitCode);
    }

    [TestMethod]
    public void Open_PreprocessorThatCannotStart_ThrowsRipgrepsMessage()
    {
        FakeChildProcessStarter starter = new();
        starter.Unstartable.Add("nosuchprog");
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "nosuchprog" }, starter);

        ChildProcessFailedException error = Assert.ThrowsExactly<ChildProcessFailedException>(() => opener.Open("a.txt"));

        Assert.AreEqual("preprocessor command could not start: '\"nosuchprog\" \"a.txt\"': No such file or directory (os error 2)", error.Message);
    }

    [TestMethod]
    public void Read_PreprocessorThatFails_ThrowsRipgrepsMessageWithItsStandardErrorAtTheEndOfItsOutput()
    {
        // Measured: rg 16.0.0 with a --pre batch file that writes "err" to stderr and exits 3 prints
        // "rg: a.txt: preprocessor command failed: '<cmd>': " then "err" between two lines of 79 dashes, and exits 2.
        FakeChildProcessStarter starter = new() { Output = "out\n", StandardError = "err\r\n", ExitCode = 3 };
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { Preprocessor = "fail" }, starter);
        using ChildProcessInput input = opener.Open("a.txt")!;
        byte[] buffer = new byte[64];

        Assert.AreEqual(4, input.Read(buffer, 0, buffer.Length));
        ChildProcessFailedException error = Assert.ThrowsExactly<ChildProcessFailedException>(() => input.Read(buffer, 0, buffer.Length));

        string dashes = new('-', 79);
        Assert.AreEqual($"preprocessor command failed: '\"fail\" \"a.txt\"': \n{dashes}\nerr\n{dashes}", error.Message);
        input.Finish();
        Assert.AreEqual(1, starter.Last!.WaitCount);
    }

    [TestMethod]
    public void Read_DecompressorThatFailsSilently_ThrowsStderrIsEmpty()
    {
        FakeChildProcessStarter starter = new() { Output = string.Empty, ExitCode = 1 };
        PreprocessedInputOpener opener = Opener(new PreprocessingOptions { SearchZip = true }, starter);
        using ChildProcessInput input = opener.Open("b.gz")!;

        ChildProcessFailedException error = Assert.ThrowsExactly<ChildProcessFailedException>(() => input.ReadByte());

        Assert.AreEqual("<stderr is empty>", error.Message);
    }
}
