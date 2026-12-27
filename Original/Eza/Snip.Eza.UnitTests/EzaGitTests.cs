using System.Runtime.InteropServices;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Tree;

namespace Snip.Eza;

/// <summary>
/// <c>snip list</c>'s <c>--git</c>, <c>--git-repos</c>, <c>--git-repos-no-status</c>, <c>--git-ignore</c> and <c>--no-git</c> end to
/// end over repositories written by hand, pinned to what eza 0.23.5 printed for repositories git made in the same state.
/// </summary>
[TestClass]
public sealed class EzaGitTests
{
    private const int OwnerMayReadAndWrite = 0x180;
    private const string E = "\u001b";
    private static readonly char Separator = Path.DirectorySeparatorChar;

    [TestMethod]
    public void Run_Git_ShowsEachEntrysStagedAndUnstagedLetters()
    {
        using GitTree tree = new();

        (int exitCode, string output, string error) = tree.Long("--git", "-a", tree.PathOf("r"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            "-I .git\n-- .gitignore\n-I build\n-- clean.txt\n-- empty\n-M mod.txt\n-N new.txt\nN- staged.txt\n-N sub\n-I x.log\n",
            output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_GitWithHeader_HeadsTheColumnGit()
    {
        using GitTree tree = new();

        Assert.AreEqual("Git Name\n -N new.txt\n -- x.txt\n -I y.log\n", tree.Long("--git", "-h", tree.PathOf("r", "sub")).Output);
    }

    [TestMethod]
    public void Run_GitInColour_PaintsEachLetter()
    {
        using GitTree tree = new();

        string output = tree.Long("--git", "--color=always", "-f", tree.PathOf("r")).Output;

        Assert.AreEqual(
            $"{E}[1;90m--{E}[0m clean.txt\n{E}[1;90m-{E}[0m{E}[34mM{E}[0m mod.txt\n{E}[1;90m-{E}[0m{E}[32mN{E}[0m new.txt\n"
            + $"{E}[32mN{E}[1;90m-{E}[0m staged.txt\n{E}[1;90m-{E}[0m{E}[2mI{E}[0m x.log\n",
            output);
    }

    [TestMethod]
    public void Run_GitTree_GivesTheArgumentTheWholeRepositorysStatus()
    {
        using GitTree tree = new();

        string output = tree.Long("--git", "--no-quotes", "-T", tree.PathOf("r")).Output;

        Assert.AreEqual(
            $"NN {tree.Root}{Separator}r\n-I ├── build\n-I │   └── o.js\n-- ├── clean.txt\n-- ├── empty\n-M ├── mod.txt\n-N ├── new.txt\n"
            + "N- ├── staged.txt\n-N ├── sub\n-N │   ├── new.txt\n-- │   ├── x.txt\n-I │   └── y.log\n-I └── x.log\n",
            output);
    }

    [TestMethod]
    public void Run_GitWithDotAndDotDotAtTheTop_GivesBothTheTopsStatus()
    {
        using GitTree tree = new();

        Assert.StartsWith("NN .\nNN ..\n-I .git\n", tree.Long("--git", "-aa", tree.PathOf("r")).Output);
        Assert.StartsWith("-N .\nNN ..\n-N new.txt\n", tree.Long("--git", "-aa", tree.PathOf("r", "sub")).Output);
    }

    [TestMethod]
    public void Run_GitOverSeveralDirectories_ShowsTheColumnOnlyInARepository()
    {
        using GitTree tree = new();
        string sub = tree.PathOf("r", "sub");
        string plain = tree.PathOf("plain");

        string output = tree.Long("--git", "--no-quotes", sub, plain).Output;

        Assert.AreEqual($"{sub}:\n-N new.txt\n-- x.txt\n-I y.log\n\n{plain}:\nq.txt\n", output);
    }

    [TestMethod]
    public void Run_GitOverFiles_ShowsTheColumnWhenOneIsInARepository()
    {
        using GitTree tree = new();
        string plain = tree.PathOf("plain", "q.txt");

        string both = tree.Long("--git", "--no-quotes", plain, tree.PathOf("r", "mod.txt")).Output;
        string alone = tree.Long("--git", "--no-quotes", plain).Output;

        Assert.AreEqual($"-M {tree.PathOf("r")}{Separator}mod.txt\n-- {tree.PathOf("plain")}{Separator}q.txt\n", both);
        Assert.AreEqual($"{tree.PathOf("plain")}{Separator}q.txt\n", alone);
    }

    [TestMethod]
    [DataRow("--git", "plain\nr\nrepos\n")]
    [DataRow("--git-repos", "- -    plain\n+ main r\n- -    repos\n")]
    public void Run_AboveARepository_ShowsNoStatusButTheRepository(string option, string expected)
    {
        using GitTree tree = new();

        Assert.AreEqual(expected, tree.Long(option, tree.Root).Output);
    }

    [TestMethod]
    [DataRow("--git-repos", "| HEAD  det\n- -     file\n- -     folder\n| main  main\n+ topic topic\n| -     unborn\n")]
    [DataRow("--git-repos-no-status", "HEAD  det\n- -   file\n-     folder\nmain  main\ntopic topic\n-     unborn\n")]
    public void Run_GitRepos_ShowsStateAndBranchOrTheBranchAlone(string option, string expected)
    {
        using GitTree tree = new();

        Assert.AreEqual(expected, tree.Long(option, tree.PathOf("repos")).Output);
    }

    [TestMethod]
    public void Run_GitReposWithBothOptions_ShowsTheState()
    {
        using GitTree tree = new();

        Assert.AreEqual("Git Repo Name\n| main   main\n", tree.Long("--git-repos", "--git-repos-no-status", "-hD", "-I", "[!m]*", tree.PathOf("repos")).Output);
    }

    [TestMethod]
    public void Run_GitReposInColour_PaintsStateAndBranch()
    {
        using GitTree tree = new();

        string output = tree.Long("--git-repos", "--color=always", tree.PathOf("repos")).Output;

        Assert.AreEqual(
            $"{E}[32m|{E}[0m {E}[33mHEAD{E}[0m  {E}[1;34mdet{E}[0m\n{E}[1;90m-{E}[0m {E}[1;90m-{E}[0m     file\n"
            + $"{E}[1;90m-{E}[0m {E}[1;90m-{E}[0m     {E}[1;34mfolder{E}[0m\n{E}[32m|{E}[0m {E}[32mmain{E}[0m  {E}[1;34mmain{E}[0m\n"
            + $"{E}[1;33m+{E}[0m {E}[33mtopic{E}[0m {E}[1;34mtopic{E}[0m\n{E}[32m|{E}[0m {E}[1;90m-{E}[0m     {E}[1;34munborn{E}[0m\n",
            output);
    }

    [TestMethod]
    public void Run_GitAndGitRepos_ShowsBothColumns()
    {
        using GitTree tree = new();

        Assert.AreEqual("-N - - new.txt\n-- - - x.txt\n-I - - y.log\n", Without(tree.Long("--git", "--git-repos", tree.PathOf("r", "sub"), tree.PathOf("r")).Output));

        static string Without(string output) => output[(output.IndexOf('\n') + 1)..output.IndexOf("\n\n", StringComparison.Ordinal)] + "\n";
    }

    [TestMethod]
    public void Run_GitReposInsideARepositoryOrWithout_ShowsNoColumn()
    {
        using GitTree tree = new();

        Assert.AreEqual("new.txt\nx.txt\ny.log\n", tree.Long("--git-repos", tree.PathOf("r", "sub")).Output);
        Assert.AreEqual("q.txt\n", tree.Long("--git-repos", tree.PathOf("plain")).Output);
    }

    [TestMethod]
    [DataRow("--git")]
    [DataRow("--git-repos")]
    [DataRow("--git-repos-no-status")]
    public void Run_NoGitOrTheOverrideVariable_ShowsNoColumn(string option)
    {
        using GitTree tree = new();

        string main = tree.PathOf("repos", "main");
        Assert.AreEqual("a\n", tree.Long(option, "--no-git", main).Output);
        tree.Environment["EZA_OVERRIDE_GIT"] = string.Empty;
        Assert.AreEqual("a\n", tree.Long(option, main).Output);
    }

    [TestMethod]
    public void Run_GitWithoutLong_AddsNothing()
    {
        using GitTree tree = new();

        Assert.AreEqual((0, "new.txt\nx.txt\ny.log\n", string.Empty), tree.Run("--git", "--git-repos", "-1", tree.PathOf("r", "sub")));
    }

    [TestMethod]
    [DataRow(new[] { "-1a" }, ".gitignore\nclean.txt\nempty\nmod.txt\nnew.txt\nstaged.txt\nsub\n")]
    [DataRow(new[] { "-1", "--no-git" }, "clean.txt\nempty\nmod.txt\nnew.txt\nstaged.txt\nsub\n")]
    public void Run_GitIgnore_LeavesOutWhatGitIgnores(string[] options, string expected)
    {
        using GitTree tree = new();
        tree.Environment["EZA_OVERRIDE_GIT"] = "1";

        Assert.AreEqual((0, expected, string.Empty), tree.Run(["--git-ignore", .. options, tree.PathOf("r")]));
    }

    /// <summary>eza passes over a device too, but waits for ever on a named pipe (ADR-0383).</summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("file", "")]
    [DataRow("pipe", "new.txt\n")]
    [DataRow("/dev/zero", "new.txt\n")]
    [DataRow("/dev/null", "new.txt\n")]
    public void Run_GitIgnoreWithUnixGlobalExcludesThatIsNoRegularFile_PassesOverIt(string target, string untracked)
    {
        using GitTree tree = new();
        string home = Directory.CreateDirectory(tree.PathOf("home")).FullName;
        tree.Environment["HOME"] = home;
        File.WriteAllText(Path.Join(home, ".gitconfig"), "[core]\n\texcludesFile = ~/ex\n");
        File.WriteAllText(Path.Join(home, "file"), "new.txt\n");
        Assert.AreEqual(0, MakeNamedPipe(Path.Join(home, "pipe"), OwnerMayReadAndWrite));
        File.CreateSymbolicLink(Path.Join(home, "ex"), target);

        string expected = $"clean.txt\nempty\nmod.txt\n{untracked}staged.txt\nsub\n";
        Assert.AreEqual((0, expected, string.Empty), tree.Run("--git-ignore", "-1", tree.PathOf("r")));
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);

    [TestMethod]
    public void Run_GitIgnoreRecursing_FiltersEachDirectory()
    {
        using GitTree tree = new();
        string top = tree.PathOf("r");

        string output = tree.Run("--git-ignore", "--no-quotes", "-1RD", top).Output;
        string sub = tree.Run("--git-ignore", "-T", tree.PathOf("r", "sub")).Output;

        Assert.AreEqual($"empty\nsub\n\n{top}{Separator}empty:\n\n{top}{Separator}sub:\n", output);
        Assert.EndsWith("sub\n├── new.txt\n└── x.txt\n", sub.Replace("'", string.Empty, StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_GitIgnore_NeverLeavesOutAnArgumentOrWhatIsInNoArgumentsRepository()
    {
        using GitTree tree = new();

        Assert.EndsWith("x.log\n", tree.Run("--git-ignore", "-1", tree.PathOf("r", "x.log")).Output);
        Assert.EndsWith("\n        ├── x.txt\n        └── y.log\n", tree.Run("--git-ignore", "-T", "-I", "repos|x.log|staged.txt", tree.Root).Output);
    }

    [TestMethod]
    [DataRow(false, "include")]
    [DataRow(false, "includeIf \"gitdir:{root}/r/\"")]
    [DataRow(false, "includeIf \"gitdir/i:{root}/R/\"")]
    [DataRow(false, "includeIf \"onbranch:main\"")]
    [DataRow(true, "include")]
    [DataRow(true, "includeIf \"gitdir/i:{root}/R/.git\"")]
    public void Run_GitWithAnExcludesFileNamedByAnIncludedFile_IgnoresWhatItNames(bool inRepository, string section)
    {
        using GitTree tree = new();
        string home = Directory.CreateDirectory(tree.PathOf("home")).FullName;
        tree.Environment["HOME"] = home;
        File.WriteAllText(Path.Join(home, "excludes"), "new.txt\n");
        File.WriteAllText(Path.Join(home, "work"), "[core]\n\texcludesFile = ~/excludes\n");
        string configuration = inRepository ? tree.PathOf("r", ".git", "config") : Path.Join(home, ".gitconfig");
        string root = tree.Root.Replace('\\', '/');
        File.AppendAllText(configuration, $"\n[{section.Replace("{root}", root, StringComparison.Ordinal)}]\n\tpath = {tree.PathOf("home", "work").Replace('\\', '/')}\n");

        Assert.Contains("\n-I new.txt\n", tree.Long("--git", tree.PathOf("r")).Output);
        Assert.AreEqual((0, "clean.txt\nempty\nmod.txt\nstaged.txt\nsub\n", string.Empty), tree.Run("--git-ignore", "-1", tree.PathOf("r")));
    }

    /// <summary>
    /// <c>r</c>, a repository with every common status; <c>repos</c>, one of each kind of repository; and <c>plain</c>, in none.
    /// </summary>
    private sealed class GitTree : IDisposable
    {
        private readonly EzaFixture fixture = new();

        public GitTree()
        {
            // On macOS the temporary directory is behind a link, below which eza's answers for a link apply.
            Root = Path.Join(new FileSystemDirectorySource((path, _) => new SystemEntryMetadataReader().Read(path)).IdentityOf(fixture.Root), "g");
            Directory.CreateDirectory(PathOf("r", "empty"));
            Directory.CreateDirectory(PathOf("repos", "folder"));
            Write("mm\n", "r", "mod.txt");
            Write("c\n", "r", "clean.txt");
            Write("*.log\n/build\n", "r", ".gitignore");
            Write("s\n", "r", "staged.txt");
            Write("x\n", "r", "sub", "x.txt");
            foreach (string[] path in new string[][] { ["r", "new.txt"], ["r", "sub", "new.txt"], ["r", "sub", "y.log"], ["r", "x.log"], ["r", "build", "o.js"], ["plain", "q.txt"], ["repos", "file"], ["repos", "topic", "z"] })
            {
                Write("n\n", path);
            }

            HandWrittenRepository.Create(
                PathOf("r"),
                "main",
                (".gitignore", "*.log\n/build\n", "*.log\n/build\n"),
                ("clean.txt", "c\n", "c\n"),
                ("mod.txt", "m\n", "m\n"),
                ("staged.txt", null, "s\n"),
                ("sub/x.txt", "x\n", "x\n"));
            foreach ((string name, string? branch) in new[] { ("main", "main"), ("topic", "topic"), ("det", null) })
            {
                Write("a\n", "repos", name, "a");
                HandWrittenRepository.Create(PathOf("repos", name), branch, ("a", "a\n", "a\n"));
            }

            HandWrittenRepository.Create(PathOf("repos", "unborn"), "main");
        }

        public string Root { get; }

        public Dictionary<string, string> Environment => fixture.Environment;

        public string PathOf(params string[] parts) => Path.Join([Root, .. parts]);

        public (int ExitCode, string Output, string Error) Run(params string[] arguments) => fixture.Run(arguments);

        public (int ExitCode, string Output, string Error) Long(params string[] arguments) =>
            fixture.Run(["-l", "--no-time", "--no-permissions", "--no-filesize", "--no-user", .. arguments]);

        public void Dispose() => fixture.Dispose();

        private void Write(string content, params string[] path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathOf(path))!);
            File.WriteAllText(PathOf(path), content);
        }
    }
}
