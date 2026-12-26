using System.Text;
using Snip.Command.Abstractions;
using Snip.StandardStreams;
using Snip.UnixPaths;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> on names that are not UTF-8, each beside one that holds a real U+FFFD, which is how .NET reads such a byte. The expected
/// bytes were measured on fd 10.5.2 for Linux (ADR-0454).
/// </summary>
[TestClass]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class FdNameBytesTests
{
    // Bytes, because an attribute cannot hold half of a surrogate pair. Each reads as the name with U+FFFD beside it.
    private static readonly string Bad = PathBytes.TextOf([.. "bad"u8, 0xFF]);
    private static readonly string Folder = PathBytes.TextOf([.. "d"u8, 0xFF]);
    private static readonly string Inner = PathBytes.TextOf([.. "in"u8, 0xFE]);
    private static readonly string Link = PathBytes.TextOf([.. "l"u8, 0xFF]);
    private static readonly string Cut = PathBytes.TextOf([.. "cut"u8, 0xE2, 0x82]);

    private readonly RawNameDirectory tree = new();

    [TestCleanup]
    public void DeleteTree() => tree.Dispose();

    [TestMethod]
    public void Run_ToAPipe_WritesTheBytesOfEachName()
    {
        tree.AddFile(Bad).AddFile("bad\uFFFD");

        CollectionAssert.AreEqual((byte[])[.. "./bad"u8, 0xFF, 0, .. "./bad\uFFFD\0"u8], Run("-0", "bad").Bytes);
        CollectionAssert.AreEqual((byte[])[.. "bad"u8, 0xFF, .. "|bad"u8, 0xFF, .. "\nbad\uFFFD|bad\uFFFD\n"u8], Run("--format", "{}|{/.}", "--path-separator", "/", "bad").Bytes);
    }

    [TestMethod]
    public void Run_ToAWriterOfTheCallersOwn_GivesValidText()
    {
        tree.AddFile(Bad).AddFile(Cut);

        using StringWriter output = new();
        _ = RunOver(output, isTerminal: false, tree.FullPath, []);

        Assert.AreEqual("bad\uFFFD\ncut\uFFFD\n", output.ToString());
    }

    [TestMethod]
    public void Run_AtATerminalOrWithAnotherSeparator_WritesOneReplacementCharacterForACharacterCutShort()
    {
        tree.AddDirectory(Folder).AddFile(Folder + "/" + Cut);

        Assert.AreEqual("d\uFFFD/cut\uFFFD\n", RunAtATerminal("cut"));
        Assert.AreEqual("d\uFFFD+cut\uFFFD\n", Run("--path-separator", "+", "cut").Text);
    }

    [TestMethod]
    public void Run_ControlByteAtATerminal_IsNeverSentToIt()
    {
        tree.AddFile(PathBytes.TextOf([.. "c1"u8, 0x9B, .. "31m"u8]));

        Assert.AreEqual("c1\uFFFD31m\n", RunAtATerminal());
    }

    [TestMethod]
    public void Run_Coloured_ColoursALinkAndAnExecutableAndLeavesAFilePlain()
    {
        tree.AddFile(Bad).AddLink(Link, Bad).AddFile("x" + Bad, isExecutable: true).AddLink("o" + Bad, "nowhere").AddDirectory(Folder);

        Assert.AreEqual(
            "bad\uFFFD\n\e[34md\uFFFD\e[0m\e[34m/\e[0m\n\e[36ml\uFFFD\e[0m\n\e[35mobad\uFFFD\e[0m\n\e[33mxbad\uFFFD\e[0m\n",
            Run("--color", "always").Text);
    }

    [TestMethod]
    public void Run_TypeSizeAndTime_AreThoseOfTheFileItself()
    {
        tree.AddFile(Bad, "1111").AddFile("bad\uFFFD", "22222222", isExecutable: true).AddFile("x" + Bad, isExecutable: true);

        Assert.AreEqual($"bad\uFFFD\n{"x" + Bad}\n", Run("-t", "x").Text);
        Assert.AreEqual($"{"x" + Bad}\n", Run("-t", "e").Text);
        Assert.AreEqual($"{Bad}\n", Run("-S", "4b").Text);
        Assert.AreEqual($"{Bad}\nbad\uFFFD\n{"x" + Bad}\n", Run("--changed-within", "1d").Text);
        Assert.AreEqual(string.Empty, Run("--changed-before", "1d").Text);
    }

    [TestMethod]
    public void Run_FolderThatIsNotUtf8_ListsItsOwnEntriesByItsOwnIgnoreFile()
    {
        tree.AddDirectory(Folder).AddFile(Folder + "/" + Inner).AddFile(Folder + "/skip").AddFile(Folder + "/.ignore", "skip\n");
        tree.AddDirectory("d\uFFFD").AddFile("d\uFFFD/other").AddFile("d\uFFFD/.ignore", "in*\n").AddDirectory("e" + Folder);

        Assert.AreEqual($"{Folder}/\n{Folder}/{Inner}\nd\uFFFD/\nd\uFFFD/other\ne{Folder}/\n", Run().Text);
        Assert.AreEqual($"e{Folder}/\n", Run("-t", "e", "-t", "d").Text);
    }

    [TestMethod]
    public void Run_SearchPathOrWorkingDirectoryThatIsNotUtf8_IsNotTheOneBesideIt()
    {
        tree.AddDirectory(Folder).AddFile(Folder + "/" + Inner).AddDirectory("d\uFFFD").AddFile("d\uFFFD/other");

        Assert.AreEqual($"{Folder}/{Inner}\n", Run(".", "d\uFFFD").Text, "the argument as .NET reads it");
        Assert.AreEqual($"{tree.FullPath}/{Folder}/{Inner}\n", RunIn(tree.FullPath + "/" + Folder, "-a").Text);

        using StringWriter error = new();
        FdCommand command = new(Search(isTerminal: false), () => tree.FullPath) { KeepArgumentBytes = _ => [".", "zz" + Cut] };
        Assert.AreEqual(1, command.Run(new SnipInvocation([".", "zz\uFFFD"], TextReader.Null, TextWriter.Null, error, CancellationToken.None)));
        StringAssert.StartsWith(error.ToString(), "[fd error]: Search path \"zzcut\uFFFD\" is not a directory.\n");
    }

    [TestMethod]
    public void Run_FollowingLinks_ReadsTheTargetByItsBytes()
    {
        tree.AddFile(Bad, "1111").AddFile("bad\uFFFD", "22222222").AddLink("to", Bad).AddLink(Link, Bad).AddLink("o" + Bad, "nowhere").AddLink("s" + Bad, "s" + Bad);

        Assert.AreEqual($"{Bad}\n{Link}\nto\n", Run("-L", "-S", "4b").Text);
        Assert.AreEqual($"o{Bad}\n", Run("-L", "-t", "l").Text);
        StringAssert.StartsWith(Run("-L", "--show-errors", "nothing").Error, "[fd error]: ./sbad\uFFFD: ");
    }

    [TestMethod]
    public void Run_FollowedLoopThroughAFolderThatIsNotUtf8_IsFound()
    {
        tree.AddDirectory(Folder).AddLink(Folder + "/up", "../" + Folder);

        Assert.AreEqual("[fd error]: File system loop found: ./d\uFFFD/up points to an ancestor ./d\uFFFD\n", Run("-L", "--show-errors", "nothing").Error);
    }

    private static FdSearch Search(bool isTerminal) => new(
        FdPathFiles.WalkedDisk,
        FdPathFiles.IgnoreFiles,
        NoGlobalIgnoreFiles.Create(),
        FdEntryInspector.ForCurrentPlatform,
        TimeProvider.System,
        name => name == FdSearch.LsColorsVariable ? "ln=36:fi=32:ex=33:di=34:or=35" : null,
        () => isTerminal,
        FdSearch.LaunchProcesses);

    private static (string Error, int ExitCode) RunOver(TextWriter output, bool isTerminal, string workingDirectory, string[] arguments)
    {
        using StringWriter error = new();
        FdCommand command = new(Search(isTerminal), () => workingDirectory) { KeepArgumentBytes = ByBytes };
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (error.ToString(), exitCode);
    }

    // The process's own command line is the test host's, so its bytes are given here.
    private static IReadOnlyList<string> ByBytes(IReadOnlyList<string> arguments) =>
        arguments.Contains("d\uFFFD") ? [.. arguments.Select(argument => argument == "d\uFFFD" ? Folder : argument)] : arguments;

    private (byte[] Bytes, string Text, string Error) Run(params string[] arguments) => RunIn(tree.FullPath, arguments);

    private static (byte[] Bytes, string Text, string Error) RunIn(string workingDirectory, params string[] arguments)
    {
        RecordingDescriptor written = new();
        using StreamWriter output = new(new DescriptorStream(written, FileAccess.Write), new UTF8Encoding(false)) { AutoFlush = true };
        (string error, int exitCode) = RunOver(output, isTerminal: false, workingDirectory, arguments);

        Assert.AreEqual(0, exitCode, error);
        return ([.. written.Bytes], PathBytes.TextOf([.. written.Bytes]), error);
    }

    private string RunAtATerminal(params string[] arguments)
    {
        using StringWriter output = new();
        _ = RunOver(output, isTerminal: true, tree.FullPath, ["--color", "never", .. arguments]);
        return output.ToString();
    }

    private sealed class RecordingDescriptor : IStandardDescriptor
    {
        public List<byte> Bytes { get; } = [];

        public string? FindPipeName() => null;

        public int? Read(Span<byte> buffer) => throw new NotSupportedException();

        public int Write(ReadOnlySpan<byte> bytes)
        {
            Bytes.AddRange(bytes);
            return bytes.Length;
        }
    }
}
