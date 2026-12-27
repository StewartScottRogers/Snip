using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary><c>snip find</c> with <c>-q</c>, <c>--max-results</c> and <c>-1</c>: what is printed, the exit code and where the search ends.</summary>
[TestClass]
public sealed class FdResultLimitTests
{
    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-limit-" + Guid.NewGuid().ToString("N"));
        foreach (string directory in new[] { "one", "two" })
        {
            Directory.CreateDirectory(Path.Join(root, directory));
            File.WriteAllText(Path.Join(root, directory, "x"), "x");
            File.WriteAllText(Path.Join(root, directory, "y"), "y");
        }
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("-1", "one/")]
    [DataRow("--max-results 2", "one/ one/x")]
    [DataRow("--max-results 0 -t f", "one/x one/y two/x two/y")]
    [DataRow("--max-results 9 -t f", "one/x one/y two/x two/y")]
    [DataRow("--max-results 3 . one two -t f", "one/x one/y two/x")]
    [DataRow("-1 . two one", "two/x")]
    [DataRow("--max-results 1 --prune two", "two/")]
    public void Run_MaxResults_EndsTheSearchAfterThatMany(string commandLine, string expected)
    {
        (int exitCode, string output) = Run(commandLine);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, string.Join(' ', output.Replace('\\', '/').Split('\n', StringSplitOptions.RemoveEmptyEntries)));
    }

    [TestMethod]
    [DataRow("-q x", 0)]
    [DataRow("--has-results -t f . two one", 0)]
    [DataRow("-q absent", 1)]
    [DataRow("-q -S +1g", 1)]
    [DataRow("-1 absent", 0)]
    public void Run_Quiet_PrintsNothingAndSaysByItsExitCodeWhetherAnythingMatched(string commandLine, int expected)
    {
        (int exitCode, string output) = Run(commandLine);

        Assert.AreEqual(expected, exitCode);
        Assert.AreEqual(string.Empty, output);
    }

    // A link to nothing reaches the search as a problem, after which the walk goes on to the next entry.
    [TestMethod]
    public void Run_MaxResultsReachedAtALinkToNothing_ReportsNothingAfterIt()
    {
        foreach (string name in new[] { "gone-a", "gone-b" })
        {
            string link = Path.Join(root, "one", name);
            if (OperatingSystem.IsWindows())
            {
                DirectoryJunction.Create(link, Path.Join(root, "nowhere"));
            }
            else
            {
                Directory.CreateSymbolicLink(link, "nowhere");
            }
        }

        (int exitCode, string output) = Run("-L -1 gone|x one");

        // A link is removed by itself: deleting the whole tree would go into it.
        foreach (string name in new[] { "gone-a", "gone-b" })
        {
            // Off Windows a link to nothing is a file to .NET, whose Directory.Delete throws for it.
            string link = Path.Join(root, "one", name);
            if (OperatingSystem.IsWindows())
            {
                Directory.Delete(link);
            }
            else
            {
                File.Delete(link);
            }
        }

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("one/gone-a", output.Replace('\\', '/').TrimEnd('\n'));
    }

    private (int ExitCode, string Output) Run(string commandLine)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System);

        int exitCode = new FdCommand(search, () => root).Run(new SnipInvocation(commandLine.Split(' '), TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(string.Empty, error.ToString());
        return (exitCode, output.ToString());
    }
}
