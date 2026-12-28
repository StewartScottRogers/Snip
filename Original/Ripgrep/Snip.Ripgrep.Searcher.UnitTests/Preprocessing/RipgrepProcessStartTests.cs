using System.ComponentModel;
using Snip.ProgramStart;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Pins what is started for each command, measured with rg 16.0.0 on Windows and Linux (ADR-0398, ADR-0569). Both systems' rules are tested on every system.</summary>
[TestClass]
public sealed class RipgrepProcessStartTests
{
    private const string BatchFileRefusal = "`Command` rejects batch scripts that contain contain `\"`, `^` or `%` or end with `\\`";

    [TestMethod]
    [DataRow(@"C:\t\pre.bat", @".\d&ver&e.txt", @"""C:\t\pre.bat"" "".\d&ver&e.txt""")]
    [DataRow(@"C:\t\pre.cmd", @".\d&ver&e.txt", @"""C:\t\pre.cmd"" "".\d&ver&e.txt""")]
    [DataRow(@"C:\t\PRE.BAT. ", "a|b", @"""C:\t\PRE.BAT. "" ""a|b""")]
    [DataRow(@"C:\t\a&b.bat", "x.txt", @"""C:\t\a&b.bat"" x.txt")]
    [DataRow(@"C:\t\pre.bat", "c%OS%.txt", @"""C:\t\pre.bat"" ""c%%cd:~,%OS%%cd:~,%.txt""")]
    [DataRow(@"C:\t\pre.bat", "f^g.txt", @"""C:\t\pre.bat"" ""f^g.txt""")]
    [DataRow(@"C:\t\pre.bat", "a<b>c(d)!e!", @"""C:\t\pre.bat"" ""a<b>c(d)!e!""")]
    [DataRow(@"C:\t\pre.bat", "a\"&ver&\"b", @"""C:\t\pre.bat"" ""a""""&ver&""""b""")]
    [DataRow(@"C:\t\pre.bat", "a b", @"""C:\t\pre.bat"" ""a b""")]
    [DataRow(@"C:\t\pre.bat", @"dir\", @"""C:\t\pre.bat"" ""dir\\""")]
    [DataRow(@"C:\t\pre.bat", "-dash.txt", @"""C:\t\pre.bat"" -dash.txt")]
    public void For_BatchFileOnWindows_GivesCmdNothingToRunInTheArgument(string program, string argument, string expected)
    {
        WindowsSpawnRequest start = RipgrepProcessStart.ForWindows(new ChildProcessCommand(program, [argument], argument), OnWindows(program));

        Assert.AreEqual(@"C:\Windows\System32\cmd.exe", start.Path);
        Assert.AreEqual($"cmd.exe /e:ON /v:OFF /d /c \"{expected}\"", start.CommandLine);
    }

    [TestMethod]
    [DataRow(@".\pre.bat", @"C:\here\.\pre.bat")]
    [DataRow(@"\\?\C:\t\pre.bat", @"C:\t\pre.bat")]
    [DataRow(@"\\?\UNC\server\share\pre.bat", @"\\?\UNC\server\share\pre.bat")]
    public void For_BatchFileOnWindows_GivesCmdItsFullPath(string program, string expected)
    {
        WindowsSpawnRequest start = RipgrepProcessStart.ForWindows(new ChildProcessCommand(program, [], null), OnWindows(program));

        Assert.AreEqual($"cmd.exe /e:ON /v:OFF /d /c \"\"{expected}\"\"", start.CommandLine);
    }

    [TestMethod]
    public void For_BatchFileInACurrentDirectoryWithAVariableInItsName_IsRefused() =>
        AssertRefused(BatchFileRefusal, @".\pre.bat", OnWindows(@".\pre.bat") with { CurrentDirectory = () => @"C:\%OS%" });

    [TestMethod]
    [DataRow(@"C:\t\%OS%.bat")]
    [DataRow(@"C:\100%\pre.cmd")]
    [DataRow(@"C:\t\f^g.bat")]
    [DataRow("C:\\t\\a\"b.bat")]
    public void For_BatchFileWhosePathCmdWouldChange_IsRefused(string program) => AssertRefused(BatchFileRefusal, program, OnWindows(program));

    [TestMethod]
    [DataRow("a\nver")]
    [DataRow("a\rver")]
    [DataRow("a\0ver")]
    public void For_LineBreakGivenToABatchFile_IsRefused(string argument) =>
        AssertRefused("batch file arguments are invalid", @"C:\t\pre.bat", OnWindows(@"C:\t\pre.bat"), argument);

    [TestMethod]
    [DataRow(@"C:\t\")]
    [DataRow("C:/t/")]
    public void For_DirectoryOnWindows_IsRefused(string program) => AssertRefused("program path has no file name", program, OnWindows(program));

    [TestMethod]
    [DataRow(@"C:\t\pre.exe", @"C:\t\pre.exe")]
    [DataRow(@"C:\t\pre", @"C:\t\pre.exe")]
    [DataRow(@"C:\t\my.tool", @"C:\t\my.tool.exe")]
    [DataRow(@"C:\t\pre%.bat", @"C:\t\pre%.bat.exe")]
    public void For_ProgramOnWindows_StartsTheExeRustWouldUnderTheNameAsGiven(string program, string expected)
    {
        WindowsSpawnRequest start = RipgrepProcessStart.ForWindows(new ChildProcessCommand(program, ["d&ver&e.txt", "a b"], null), OnWindows(expected));

        Assert.AreEqual(expected, start.Path);
        Assert.AreEqual($"\"{program}\" d&ver&e.txt \"a b\"", start.CommandLine);
    }

    [TestMethod]
    // Measured with rg 16.0.0: only a space or a tab puts an argument in quotes.
    [DataRow("b c.txt", "\"b c.txt\"")]
    [DataRow("d\u00A0e.txt", "d\u00A0e.txt")]
    [DataRow("f&g%OS%.txt", "f&g%OS%.txt")]
    public void For_ArgumentOnWindows_IsWrittenAsRgWritesIt(string argument, string written)
    {
        WindowsSpawnRequest start = RipgrepProcessStart.ForWindows(new ChildProcessCommand(@"C:\a dir\pre.exe", [argument], null), OnWindows(@"C:\a dir\pre.exe"));

        Assert.AreEqual($"\"C:\\a dir\\pre.exe\" {written}", start.CommandLine);
    }

    [TestMethod]
    public void For_RelativeProgramAlsoBesideSnip_StartsTheOneOfTheCurrentDirectory()
    {
        WindowsSpawnRequest start = RipgrepProcessStart.ForWindows(
            new ChildProcessCommand(@"sub\pre.exe", [], null), OnWindows(@"C:\here\sub\pre.exe", @"C:\app\sub\pre.exe"));

        Assert.AreEqual(@"C:\here\sub\pre.exe", start.Path);
        Assert.AreEqual("\"sub\\pre.exe\"", start.CommandLine);
    }

    // rg starts nothing for these (measured on 16.0.0 with a configuration file); a shortened command line would run probe.
    [TestMethod]
    [DataRow("C:\\t\\probe\0x.exe", "strings passed to WinAPI cannot contain NULs")]
    [DataRow("C:\\t\\probe\0.bat", "strings passed to WinAPI cannot contain NULs")]
    public void For_NulInTheProgramOnWindows_IsRefused(string program, string message) => AssertRefused(message, program, OnWindows(@"C:\t\probe"));

    [TestMethod]
    [DataRow("C:\\t\\probe.exe\" x")]
    [DataRow("C:\\t\\a\" & calc & \"b.exe")]
    public void For_QuoteInTheProgramOnWindows_GivesTheSystemThePathAloneToRefuse(string program)
    {
        WindowsSpawnRequest start = RipgrepProcessStart.ForWindows(new ChildProcessCommand(program, ["a.txt"], null), OnWindows(@"C:\t\probe.exe"));

        Assert.AreEqual(program, start.Path);
        Assert.AreEqual(string.Empty, start.CommandLine);
    }

    [TestMethod]
    [DataRow("probe")]
    [DataRow("probe.bat")]
    public void For_NameWithoutADirectoryOnWindows_StartsNothingFromTheCurrentDirectory(string program) =>
        AssertRefused($"{new Win32Exception(2).Message} (os error 2)", program, OnWindows(program));

    [TestMethod]
    [DataRow("/bin:/usr/bin", "/usr/bin/gzip", "/usr/bin/gzip")]
    [DataRow("/bin:/usr/bin", "/usr/bin/gzip,/here/gzip", "/usr/bin/gzip")]
    [DataRow("/text:/usr/bin", "/text/gzip,/usr/bin/gzip", "/usr/bin/gzip")]
    [DataRow(null, "/usr/bin/gzip,/here/gzip", "/usr/bin/gzip")]
    [DataRow(".:/usr/bin", "./gzip,/here/gzip,/usr/bin/gzip", "./gzip")]
    [DataRow("/usr/bin:", "gzip,/here/gzip", "gzip")]
    public void ForUnix_Name_StartsTheOneOfPathUnderTheNameAsGiven(string? searchPath, string existing, string expected)
    {
        UnixSpawnRequest request = RipgrepProcessStart.ForUnix(new ChildProcessCommand("gzip", ["-d", "a\nb"], null), OnUnix(searchPath, existing.Split(',')));

        Assert.AreEqual(expected, request.Path);
        CollectionAssert.AreEqual(new[] { "gzip", "-d", "a\nb" }, request.Arguments.ToArray());
    }

    [TestMethod]
    [DataRow("gzip", "/here/gzip,/app/gzip", 2)]
    [DataRow("gzip", "/text/gzip", 13)]
    [DataRow("./gzip", "/usr/bin/gzip", 2)]
    [DataRow("/text/gzip", "/text/gzip", 13)]
    [DataRow("/usr/bin/gzip/", "/usr/bin/gzip", 20)]
    [DataRow("/usr/bin/none/", "/usr/bin/gzip", 2)]
    public void For_NothingToRunOnUnix_GivesTheSystemsError(string program, string existing, int error) =>
        AssertRefused($"{new Win32Exception(error).Message} (os error {error})", program, OnUnix("/text:/usr/bin", existing.Split(',')));

    [TestMethod]
    public void ForUnix_ArgumentNotUtf8_GivesItAsItIs()
    {
        UnixSpawnRequest request = RipgrepProcessStart.ForUnix(new ChildProcessCommand("cat", ["bad\uDCFF"], null), OnUnix("/usr/bin", ["/usr/bin/cat"]));

        Assert.AreEqual("/usr/bin/cat", request.Path);
        Assert.AreEqual("bad\uDCFF", request.Arguments[^1]);
    }

    private static void AssertRefused(string message, string program, ProgramFileSystem files, params string[] arguments)
    {
        ChildProcessStartException exception = Assert.ThrowsExactly<ChildProcessStartException>(
            () => files.IsWindows
                ? (object)RipgrepProcessStart.ForWindows(new ChildProcessCommand(program, arguments, null), files)
                : RipgrepProcessStart.ForUnix(new ChildProcessCommand(program, arguments, null), files));

        Assert.AreEqual(message, exception.Message);
    }

    // Snip runs from the folder app, in the current directory here.
    private static ProgramFileSystem OnWindows(params string[] existing) => new(
        true, _ => null, () => @"C:\here", @"C:\app", @"C:\Windows", path => existing.Contains(path) ? ProgramFileKind.Executable : ProgramFileKind.Missing);

    // As on Windows; the files in /text may not be executed.
    private static ProgramFileSystem OnUnix(string? searchPath, string[] existing) => new(
        false,
        name => name == "PATH" ? searchPath : null,
        () => "/here",
        "/app",
        string.Empty,
        path => !existing.Contains(path) ? ProgramFileKind.Missing : path.StartsWith("/text/", StringComparison.Ordinal) ? ProgramFileKind.NotExecutable : ProgramFileKind.Executable);
}
