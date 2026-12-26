using Snip.Command.Abstractions;
using Snip.Fd.Output;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>When fd writes a path's own bytes and when U+FFFD (ADR-0454). <see cref="FdNameBytesTests"/> runs it on real names, off Windows.</summary>
[TestClass]
public sealed class FdShownPathTests
{
    [TestMethod]
    public void Of_BytesThatAreNotUtf8_IsOneReplacementCharacterForACharacterCutShort()
    {
        // Not data rows: an attribute cannot hold half of a pair.
        Assert.AreEqual("cut\uFFFD", FdShownPath.Of("cut\uDCE2\uDC82", isWindows: false));
        Assert.AreEqual("a\uFFFD", FdShownPath.Of("a\uFFFD", isWindows: false));
        Assert.AreEqual("half\uDCC3\uDCA9", FdShownPath.Of("half\uDCC3\uDCA9", isWindows: true), "a Windows name holds no bytes");
    }

    [TestMethod]
    [DataRow(false, false, null, null, true)]
    [DataRow(true, false, null, null, false)]
    [DataRow(false, true, null, null, false)]
    [DataRow(false, false, "+", null, false)]
    [DataRow(false, false, "+", "{}", true)]
    [DataRow(true, false, null, "{}", false)]
    public void WritesBytes_TerminalColourAndSeparator_SayNo(bool isTerminal, bool isColoured, string? separator, string? format, bool expected)
    {
        FdOutputSettings settings = new('/', separator, false, false, format is null ? null : FdFormatTemplate.Parse(format)) { EscapesInvisibleCharacters = isTerminal };

        Assert.AreEqual(expected, FdSearch.WritesBytes(settings, isColoured));
    }

    [TestMethod]
    public void Run_ArgumentsReadAgainByTheirBytes_GiveTheSearchPathsAndNothingElse()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("snip-fd-bytes-");
        try
        {
            root.CreateSubdirectory("given").CreateSubdirectory("one");
            root.CreateSubdirectory("bybytes").CreateSubdirectory("two");
            char separator = Path.DirectorySeparatorChar;

            Assert.AreEqual($"bybytes{separator}two{separator}\n", Run(root.FullName, _ => ["nothing", "bybytes"]));
            Assert.AreEqual($"given{separator}one{separator}\n", Run(root.FullName, _ => ["--no-such-option"]));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void Run_ByteThatIsNotUtf8InAnotherArgument_IsRefusedAsFdDoes()
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdCommand command = new() { KeepArgumentBytes = _ => ["bad\uDCFF", "d\uDCFF"] };

        int exitCode = command.Run(new SnipInvocation(["bad\uFFFD", "d\uFFFD"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output.ToString());
        Assert.AreEqual("error: invalid UTF-8 was detected in one or more arguments\n\nUsage: fd [OPTIONS] [pattern] [path]...\n\nFor more information, try '--help'.\n", error.ToString());
    }

    private static string Run(string workingDirectory, Func<IReadOnlyList<string>, IReadOnlyList<string>> keepBytes)
    {
        using StringWriter output = new();
        FdSearch search = new(
            new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System, _ => null, () => false, FdSearch.LaunchProcesses);
        FdCommand command = new(search, () => workingDirectory) { KeepArgumentBytes = keepBytes };
        Assert.AreEqual(0, command.Run(new SnipInvocation([".", "given"], TextReader.Null, output, TextWriter.Null, CancellationToken.None)));
        return output.ToString();
    }
}
