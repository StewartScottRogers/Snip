using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> with the depth options, <c>--prune</c>, <c>-E</c>, <c>--ignore-file</c> and <c>--ignore-contain</c>. What each
/// list and message is was measured on fd 10.5.2.
/// </summary>
[TestClass]
public sealed class FdDepthAndExclusionTests
{
    private const string Everything = "a a/b a/b/deep a/one marked marked/inner marked/inner/x marked/tag top";

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-exclusions-" + Guid.NewGuid().ToString("N"));
        foreach (string file in new[] { "tree/top", "tree/a/one", "tree/a/b/deep", "tree/marked/tag", "tree/marked/inner/x" })
        {
            Write(file, "x");
        }

        Write("no-ones", "one\n");
        Write("one-again", "!one\n");
        Write("bad-line", "a{\ntop\n");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("--min-depth 2", "a/b a/b/deep a/one marked/inner marked/inner/x marked/tag")]
    [DataRow("--min-depth 0", Everything)]
    [DataRow("--exact-depth 2", "a/b a/one marked/inner marked/tag")]
    [DataRow("--exact-depth 0", "")]
    [DataRow("--min-depth 2 --max-depth 2", "a/b a/one marked/inner marked/tag")]
    [DataRow("--min-depth 18446744073709551615", "")]
    public void Run_DepthOptions_ShowOnlyTheDepthsAsked(string commandLine, string expected) => Assert.AreEqual(expected, Find(commandLine));

    [TestMethod]
    [DataRow("--prune ^a$", "a")]
    [DataRow("--prune .", "a marked top")]
    [DataRow("--prune --min-depth 2 .", "a/b a/one marked/inner marked/tag")]
    public void Run_Prune_DoesNotSearchADirectoryThatIsAResult(string commandLine, string expected) => Assert.AreEqual(expected, Find(commandLine));

    [TestMethod]
    [DataRow("-E a", "marked marked/inner marked/inner/x marked/tag top")]
    [DataRow("-E inner -E top", "a a/b a/b/deep a/one marked marked/tag")]
    [DataRow("-E /b", Everything)]
    [DataRow("-E a/b", "a a/one marked marked/inner marked/inner/x marked/tag top")]
    [DataRow("-E a/**", "a marked marked/inner marked/inner/x marked/tag top")]
    [DataRow("-E top/", Everything)]
    [DataRow("-E a -I -u", "marked marked/inner marked/inner/x marked/tag top")]
    public void Run_Exclude_LeavesOutWhatMatchesAndAllBelowIt(string commandLine, string expected) => Assert.AreEqual(expected, Find(commandLine));

    // Only below the first search path, "a", is /b the directory "b": a/a/b is not a/b, and marked/inner is matched whole.
    [TestMethod]
    [DataRow("-E /b . a marked", "a/one marked/inner marked/inner/x marked/tag")]
    [DataRow("-E /inner . a marked", "a/b a/b/deep a/one marked/inner marked/inner/x marked/tag")]
    public void Run_AnchoredExclude_IsMatchedFromTheFirstSearchPath(string commandLine, string expected) => Assert.AreEqual(expected, Find(commandLine));

    [TestMethod]
    [DataRow("{", "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    [DataRow("[", "unclosed character class; missing ']'")]
    [DataRow("a}", "unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)")]
    public void Run_ExcludeThatIsNoGlob_StopsTheSearch(string glob, string problem)
    {
        (int exitCode, string output, string error) = Run("-E", glob);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"[fd error]: Malformed exclude pattern: error parsing glob '!{glob}': {problem}\n", error);
    }

    [TestMethod]
    [DataRow("--ignore-file ../no-ones", "a a/b a/b/deep marked marked/inner marked/inner/x marked/tag top")]
    [DataRow("--ignore-file ../no-ones --ignore-file ../one-again", Everything)]
    [DataRow("--ignore-file ../one-again --ignore-file ../no-ones -I", "a a/b a/b/deep marked marked/inner marked/inner/x marked/tag top")]
    [DataRow("--ignore-file ../bad-line", "a a/b a/b/deep a/one marked marked/inner marked/inner/x marked/tag")]
    public void Run_IgnoreFile_AppliesTheLaterFileAboveTheEarlier(string commandLine, string expected) => Assert.AreEqual(expected, Find(commandLine));

    [TestMethod]
    public void Run_IgnoreFileThatIsMissing_ReportsItOnceAndGoesOn()
    {
        (int exitCode, string output, string error) = Run("--ignore-file", "gone", ".", "a", "marked");

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(output, "deep");
        StringAssert.StartsWith(error, "[fd error]: Malformed pattern in custom ignore file. gone: ");
        StringAssert.EndsWith(error, $" (os error {2}).\n");
        Assert.AreEqual(1, error.Count(character => character == '\n'));
    }

    [TestMethod]
    [DataRow("--ignore-contain tag", "a a/b a/b/deep a/one top")]
    [DataRow("--ignore-contain nothing --ignore-contain inner/x", "a a/b a/b/deep a/one top")]
    [DataRow("--ignore-contain x", "a a/b a/b/deep a/one marked marked/tag top")]
    [DataRow("--ignore-contain top", "")]
    public void Run_IgnoreContain_LeavesOutTheDirectoriesThatHoldTheName(string commandLine, string expected) => Assert.AreEqual(expected, Find(commandLine));

    [TestMethod]
    public void Run_IgnoreContainWithADotSegment_JoinsItToTheDirectory() => Assert.AreEqual("a a/b a/b/deep a/one top", Find("--ignore-contain inner/../tag"));

    private static string Sorted(string output) => string.Join(
        ' ',
        output.Replace('\\', '/').Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => (line.StartsWith("./", StringComparison.Ordinal) ? line[2..] : line).TrimEnd('/'))
            .Order(StringComparer.Ordinal));

    private void Write(string path, string content)
    {
        string full = Path.Join([root, .. path.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    private string Find(string commandLine)
    {
        (int exitCode, string output, string error) = Run(commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        return Sorted(output);
    }

    private (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdGlobalIgnoreFiles globalIgnoreFiles = new(
            new DiskIgnoreFileSystem(), _ => null, _ => string.Empty, RegularFileCheck.LeadsToRegularFile, OperatingSystem.IsWindows());
        FdSearch search = new(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), globalIgnoreFiles, FdEntryInspector.ForCurrentPlatform, TimeProvider.System);

        int exitCode = new FdCommand(search, () => Path.Join(root, "tree")).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));

        return (exitCode, output.ToString(), error.ToString());
    }
}
