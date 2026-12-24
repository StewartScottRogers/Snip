using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 with the switches for ignore files, in a repository and in the same tree without
/// one, with and without the user's own ignore files, and compares exit code, standard error and the lines of standard output.
/// </summary>
/// <remarks>
/// The lines are sorted first, because fd's walk order is not stable. Every file is named after the one ignore file that names it,
/// and both programs run as a user whose home and configuration directories are below the test's own directory.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdIgnoreSwitchDifferentialTests
{
    private const string WorktreeGitDirectory = "main/.git/worktrees/tree";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly string[] Names =
        ["kept", ".hid", "git", "ignore", "fdignore", "exclude", "git-global", "fd-global", "up-git", "up-ignore", "up-fdignore", "nested-git", "nested-exclude"];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("")]
    [DataRow("-u")]
    [DataRow("-uu")]
    [DataRow("-uuu")]
    [DataRow("-uu -H -I --hidden")]
    [DataRow("-u --no-hidden")]
    [DataRow("--no-hidden -u")]
    [DataRow("-u --ignore")]
    [DataRow("--ignore -u")]
    [DataRow("-H --no-hidden")]
    [DataRow("--no-hidden -H")]
    [DataRow("-I --ignore")]
    [DataRow("--ignore -I")]
    [DataRow("--no-ignore-vcs")]
    [DataRow("--no-ignore-vcs --ignore-vcs")]
    [DataRow("--ignore-vcs --no-ignore-vcs")]
    [DataRow("--no-global-ignore-file")]
    [DataRow("--no-global-ignore-file --no-ignore-vcs -H")]
    [DataRow("--no-require-git")]
    [DataRow("--no-require-git --require-git")]
    [DataRow("--require-git --no-require-git")]
    [DataRow("--no-ignore-parent")]
    [DataRow("--no-ignore-parent --ignore-parent")]
    [DataRow("--ignore-parent --no-ignore-parent")]
    [DataRow("--no-ignore-parent --no-require-git")]
    [DataRow("--no-ignore-parent . nested")]
    [DataRow("--no-require-git . nested sub")]
    [DataRow("--no-ignore-parent . sub")]
    public async Task IgnoreSwitches_WithAndWithoutTheUsersFilesAndARepository_MatchFd(string commandLine)
    {
        foreach (bool repository in new[] { true, false })
        {
            foreach (bool userFiles in new[] { true, false })
            {
                await AssertMatchesFdAsync(CreateFixture(repository), userFiles, [], commandLine);
            }
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("--no-ignore-vcs")]
    [DataRow("--no-ignore-parent")]
    [DataRow("--no-require-git")]
    public async Task WorktreeWhoseGitIsAFile_MatchesFd(string switches)
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder()
            .AddFile("main/.git/info/exclude", "exclude\n")
            .AddFile(WorktreeGitDirectory + "/commondir", "../..\n")
            .AddFile(WorktreeGitDirectory + "/info/exclude", "nested-exclude\n")
            .AddFile("tree/.git", "gitdir: ../" + WorktreeGitDirectory + "\n")
            .AddFile("tree/.gitignore", "git\n");
        AddNames(fixture, "tree/");

        await AssertMatchesFdAsync(fixture, userFiles: true, [], switches + " . tree");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("--no-ignore-vcs")]
    [DataRow("--no-ignore-parent")]
    [DataRow("--no-require-git")]
    public async Task SubmoduleWhoseGitIsAFile_MatchesFd(string switches)
    {
        FixtureTreeBuilder fixture = CreateFixture(repository: true)
            .AddFile(".git/modules/module/info/exclude", "nested-exclude\n")
            .AddFile("module/.git", "gitdir: ../.git/modules/module\n")
            .AddFile("module/.gitignore", "nested-git\n");
        AddNames(fixture, "module/");

        await AssertMatchesFdAsync(fixture, userFiles: true, [], switches + " . module");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("--no-ignore-vcs")]
    [DataRow("--no-require-git")]
    public async Task GitDirInTheEnvironment_MatchesFd(string switches) =>
        await AssertMatchesFdAsync(CreateFixture(repository: false), userFiles: true, new() { ["GIT_DIR"] = "nested/.git" }, switches);

    [TestMethod]
    [DataRow("-u=x")]
    [DataRow("--unrestricted=x")]
    [DataRow("--ignore-vcs=x")]
    [DataRow("--no-global-ignore-file=x")]
    [DataRow("-uH --nope")]
    [DataRow("-HIu --nope")]
    [DataRow("-I --nope")]
    [DataRow("--no-global-ignore-file --nope")]
    [DataRow("--no-ignore-vcs --ignore-vc")]
    [DataRow("--no-ignore-parent --require-git --no-ignore-v")]
    [DataRow("--unres")]
    [DataRow("-uz")]
    public async Task IgnoreSwitchesInACommandLineFdRefuses_MatchFd(string commandLine) =>
        await AssertMatchesFdAsync(CreateFixture(repository: true), userFiles: true, [], commandLine);

    private static FixtureTreeBuilder CreateFixture(bool repository)
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder()
            .AddFile(".gitignore", "git\n")
            .AddFile(".ignore", "ignore\n")
            .AddFile(".fdignore", "fdignore\n")
            .AddFile("nested/.git/info/exclude", "nested-exclude\n")
            .AddFile("nested/.gitignore", "nested-git\n");
        if (repository)
        {
            fixture.AddFile(".git/info/exclude", "exclude\n");
        }

        AddNames(fixture, string.Empty);
        AddNames(fixture, "sub/");
        AddNames(fixture, "nested/");
        return fixture;
    }

    private static void AddNames(FixtureTreeBuilder fixture, string directory)
    {
        foreach (string name in Names)
        {
            fixture.AddFile(directory + name, "x");
        }
    }

    private static string[] SortedLines(ProcessResult result) =>
        [.. Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchesFdAsync(FixtureTreeBuilder fixture, bool userFiles, Dictionary<string, string?> environment, string commandLine)
    {
        string? fd = UpstreamEnvironment.Find("fd", System.Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-switches-");
        try
        {
            await WriteFilesAroundTheFixtureAsync(temporary.FullName, userFiles);
            string[] arguments = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach ((string name, string? value) in EnvironmentOfUserIn(temporary.FullName))
            {
                environment.TryAdd(name, value);
            }

            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath)
                .RunAsync(new(["find"], arguments) { Environment = environment }, fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);

            string situation = $"fd {commandLine} (the user's files: {userFiles})";
            Assert.AreEqual(outcome.Upstream.ExitCode, outcome.Snip.ExitCode, situation);
            Assert.AreEqual(ErrorText(outcome.Upstream), ErrorText(outcome.Snip), situation);
            CollectionAssert.AreEqual(SortedLines(outcome.Upstream), SortedLines(outcome.Snip), $"{situation}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static string ErrorText(ProcessResult result) => Encoding.UTF8.GetString(result.StandardError.Span);

    // The ignore files here are above the fixture, which both programs run in.
    private async Task WriteFilesAroundTheFixtureAsync(string directory, bool userFiles)
    {
        Dictionary<string, string> files = new() { [".gitignore"] = "up-git\n", [".ignore"] = "up-ignore\n", [".fdignore"] = "up-fdignore\n" };
        if (userFiles)
        {
            files["home/.gitconfig"] = "[core]\n\texcludesFile = ~/excluded\n";
            files["home/excluded"] = "git-global\n";
            files["home/.config/fd/ignore"] = "fd-global\n";
            files["roaming/fd/ignore"] = "fd-global\n";
        }

        foreach ((string path, string content) in files)
        {
            FileInfo file = new(Path.Combine(directory, path));
            file.Directory!.Create();
            await File.WriteAllTextAsync(file.FullName, content, TestContext.CancellationToken);
        }
    }

    // Neither program may read the configuration of the user who runs the tests.
    private static Dictionary<string, string?> EnvironmentOfUserIn(string directory) => new()
    {
        ["MSYSTEM"] = null,
        ["GIT_DIR"] = null,
        ["HOME"] = Path.Combine(directory, "home"),
        ["USERPROFILE"] = Path.Combine(directory, "home"),
        ["APPDATA"] = Path.Combine(directory, "roaming"),
        ["XDG_CONFIG_HOME"] = null,
        ["GIT_CONFIG_GLOBAL"] = null,
        ["GIT_CONFIG_SYSTEM"] = Path.Combine(directory, "no-system-configuration"),
    };
}
