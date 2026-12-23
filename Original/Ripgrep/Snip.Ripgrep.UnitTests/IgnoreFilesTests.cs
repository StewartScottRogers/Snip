using System.Text;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Selecting;

namespace Snip.Ripgrep;

/// <summary>Pins which files ignore files leave out and how rg 16.0.0 words what is wrong with them.</summary>
[TestClass]
public sealed class IgnoreFilesTests : IDisposable
{
    private const string UnclosedX = "error parsing glob '{x': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)";

    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("", "")]
    [DataRow("--no-ignore", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--no-ignore-dot", "dot|pdot|rg")]
    [DataRow("--no-ignore-exclude", "excluded")]
    [DataRow("--no-ignore-files", "named")]
    [DataRow("--no-ignore-global", "global")]
    [DataRow("--no-ignore-parent", "excluded|pdot|pvcs")]
    [DataRow("--no-ignore-vcs", "excluded|global|pvcs|vcs")]
    [DataRow("--ignore-vcs --no-ignore", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--no-ignore-files --no-ignore --ignore", "named")]
    [DataRow("--no-ignore --ignore-parent --ignore-vcs --ignore-exclude", "dot|global|pdot|rg")]
    public void Run_IgnoreFiles_EachHasItsOption(string options, string extra) => AssertLists(options, extra);

    [TestMethod]
    [DataRow("--ignore", "")]
    [DataRow("--ignore-dot", "excluded|global|pdot|pvcs|vcs")]
    [DataRow("--ignore-exclude", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-files", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-global", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-parent", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-vcs", "dot|excluded|global|pdot|pvcs|rg")]
    public void Run_IgnoreFlagAfterNoIgnore_UndoesItsPartOnly(string option, string extra)
    {
        AssertLists("--no-ignore " + option, extra);
        AssertLists("-u " + option, extra);
    }

    // The files p... are named in the ignore files of the directory above; the others each in one of their own.
    private void AssertLists(string options, string extra)
    {
        fixture.Variables[OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME"] = Path.Join(fixture.Root, "home");
        fixture.Variables["GIT_CONFIG_GLOBAL"] = Path.Join(fixture.Root, "home", "config");
        fixture.Write("home/config", "[core]\n\texcludesFile = ~/excludes\n");
        fixture.Write("home/excludes", "global\n");
        fixture.Write(".git/info/exclude", "excluded\n");
        fixture.Write(".ignore", "pdot\n");
        fixture.Write(".gitignore", "pvcs\n");
        fixture.Write("tree/.ignore", "dot\n");
        fixture.Write("tree/.rgignore", "rg\n");
        fixture.Write("tree/.gitignore", "vcs\n");
        fixture.Write("extra", "named\n");
        foreach (string name in new[] { "dot", "excluded", "global", "kept", "named", "pdot", "pvcs", "rg", "vcs" })
        {
            fixture.Write("tree/" + name, "x\n");
        }

        RunResult result = fixture.Run($"--files --ignore-file extra {options} tree --sort path".Split(' ', StringSplitOptions.RemoveEmptyEntries));

        IEnumerable<string> expected = extra.Split('|', StringSplitOptions.RemoveEmptyEntries).Append("kept").Order(StringComparer.Ordinal);
        Assert.AreEqual(string.Concat(expected.Select(name => RipgrepFixture.Native($"tree/{name}\n"))), result.Output, options);
    }

    [TestMethod]
    public void Run_ParentRules_ApplyUnlessTurnedOff()
    {
        fixture.Write("ignored/sub/a.txt", "hello\n");
        fixture.Write("docs/.ignore", "*.txt\n");
        fixture.Write("docs/sub/a.txt", "hello\n");

        Assert.AreEqual(string.Empty, fixture.Run("--files docs/sub").Output);
        Assert.AreEqual(RipgrepFixture.Native("docs/sub/a.txt\n").Replace("docs" + Path.DirectorySeparatorChar, "docs/", StringComparison.Ordinal), fixture.Run("--files --no-ignore-parent docs/sub").Output);
    }

    [TestMethod]
    public void Run_HiddenFileAnIgnoreFileKeeps_IsSearched()
    {
        fixture.Write(".ignore", "!.hid.rs\n");

        Assert.AreEqual(".hid.rs:hello rs\n", fixture.Run("rs$").Output);
    }

    [TestMethod]
    public void From_HomeDirectory_IsThePlatformsVariable()
    {
        string windows = fixture.Write("windows/.gitconfig", "[core]\n\texcludesFile = ~/x\n");
        string unix = fixture.Write("unix/.gitconfig", "[core]\n\texcludesFile = ~/x\n");
        fixture.Variables["USERPROFILE"] = Path.GetDirectoryName(windows)!;
        fixture.Variables["HOME"] = Path.GetDirectoryName(unix)!;
        RipgrepSettings settings = RipgrepCommandLineParser.Parse(["x"], null, new DiskConfigFileReader(fixture.Root, isWindows: true)).Settings!;

        StringAssert.Contains(IgnoreSettings.From(settings, fixture.Environment with { IsWindows = true }).GlobalGitIgnoreFile, "windows");
        StringAssert.Contains(IgnoreSettings.From(settings, fixture.Environment with { IsWindows = false }).GlobalGitIgnoreFile, "unix");
    }

    [TestMethod]
    public void Run_RootWithTrailingSeparator_KeepsIt() =>
        Assert.AreEqual("src/" + RipgrepFixture.Native("sub/deep.txt\n"), fixture.Run("--files -g *.txt src/").Output);

    [TestMethod]
    public void Run_BadLineInAWalkedFile_IsReportedAndLeavesTheExitCode()
    {
        fixture.Write("tree/.ignore", "{x\n");
        fixture.Write("tree/a", "hello\n");
        string error = $"rg: {RipgrepFixture.Native("tree/.ignore")}: line 1: {UnclosedX}\n";

        RunResult named = fixture.Run("-l hello tree");
        RunResult found = fixture.Run("-l hello -g a");

        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native("tree/a\n"), error), named);
        Assert.AreEqual(0, found.ExitCode);
        Assert.AreEqual("rg: ./" + error[4..], found.Error);
        Assert.AreEqual(string.Empty, fixture.Run("--no-ignore-messages -l hello tree").Error);
        Assert.AreEqual(string.Empty, fixture.Run("--no-messages -l hello tree").Error);
    }

    [TestMethod]
    public void Run_BadLineAtTheDepthLimit_IsReportedByThreadsOnly()
    {
        fixture.Write("tree/.ignore", "{x\n");

        Assert.AreEqual(string.Empty, fixture.Run("--files -d1 -j1").Error);
        Assert.AreNotEqual(string.Empty, fixture.Run("--files -d1 -j2").Error);
    }

    [TestMethod]
    public void Run_BadLineInExclude_KeepsGitsSlash()
    {
        fixture.Write("repo/.git/info/exclude", "{x\n");

        Assert.AreEqual($"rg: {RipgrepFixture.Native("repo/.git/")}info/exclude: line 1: {UnclosedX}\n", fixture.Run("--files repo").Error);
    }

    [TestMethod]
    public void Run_BadLineAboveTheRoots_IsReportedOnceAndExits2()
    {
        fixture.Write("tree/.ignore", "{x\n");
        fixture.Write("tree/one/a", "hello\n");
        fixture.Write("tree/two/a", "hello\n");
        string shown = (OperatingSystem.IsWindows() ? @"\\?\" : string.Empty) + Path.Join(fixture.Root, "tree", ".ignore");

        RunResult result = fixture.Run("-l hello tree/one tree/two --no-ignore-messages");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual($"rg: {shown}: line 1: {UnclosedX}\n", result.Error);
        Assert.AreEqual(3, result.SortedOutput.Split('\n').Length + 1);
    }

    [TestMethod]
    public void Run_ExplicitFiles_AreReportedEachByItself()
    {
        fixture.Write("one", "{x\n{x\n");
        fixture.Write("two", [.. "a\n"u8, 0xFF, (byte)'\n']);

        RunResult result = fixture.Run("--files --ignore-file nosuch --ignore-file one --ignore-file one --ignore-file two src docs --sort path");

        string one = $"rg: one: line 1: {UnclosedX}\none: line 2: {UnclosedX}\n";
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual($"rg: nosuch: {RipgrepFixture.NotFound}\n{one}{one}rg: two: line 2: stream did not contain valid UTF-8\n", result.Error);
        Assert.AreEqual(string.Empty, fixture.Run("--files --ignore-file nosuch --no-ignore-files src").Error);
    }

    [TestMethod]
    public void ReportAbove_NetworkAndUnixPaths_AreCanonicalAsRustHasThem()
    {
        using StringWriter windows = new();
        using StringWriter unix = new();
        InvalidDataException notUtf8 = new();

        new IgnoreErrorReport(new RipgrepMessages(windows, true, true), isWindows: true).ReportAbove([new(@"\\host\share\.ignore", 1, "x", notUtf8), new(@"C:\.ignore", 1, "x", notUtf8)]);
        new IgnoreErrorReport(new RipgrepMessages(unix, true, true), isWindows: false).ReportAbove([new("/a/.ignore", 1, "x", notUtf8)]);

        Assert.AreEqual(@"rg: \\?\UNC\host\share\.ignore: line 1: stream did not contain valid UTF-8" + "\n" + @"\\?\C:\.ignore: line 1: stream did not contain valid UTF-8" + "\n", windows.ToString());
        Assert.AreEqual("rg: /a/.ignore: line 1: stream did not contain valid UTF-8\n", unix.ToString());
    }
}
