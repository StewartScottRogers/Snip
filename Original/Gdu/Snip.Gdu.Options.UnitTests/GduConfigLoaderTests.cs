namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduConfigLoaderTests
{
    private static (GduOptions Options, IReadOnlyList<string> Messages) Load(FakeConfigFileSystem files, params string[] arguments)
    {
        GduOptions options = new GduConfigLoader(files).Load(arguments, out IReadOnlyList<string> messages);
        return (options, messages);
    }

    [TestMethod]
    public void Load_UnknownKeys_AppliesTheRestAndWarnsWithLines()
    {
        FakeConfigFileSystem files = new();
        files.Files["c1.yaml"] = "no-prefix: true\nfoo: 1\nstyle:\n  bar: x\n  header:\n    hidden: yes\n";

        (GduOptions options, IReadOnlyList<string> messages) = Load(files, "--config-file", "c1.yaml");

        Assert.IsTrue(options.NoPrefix);
        CollectionAssert.AreEqual(new[] { "gdu: c1.yaml: ignoring unknown settings: foo (line 2), bar (line 4)" }, messages.ToArray());
    }

    [TestMethod]
    [DataRow("top: x\n", "line 1: cannot unmarshal !!str `x` into int")]
    [DataRow("no-prefix: \"true\"\n", "line 1: cannot unmarshal !!str `true` into bool")]
    [DataRow("top: 1\nno-prefix: true\ntop: 2\n", "line 3: mapping key \"top\" already defined at line 1")]
    [DataRow("min-size: 1.5\n", "line 1: cannot unmarshal !!float `1.5` into int64")]
    [DataRow("type: txt\n", "line 1: cannot unmarshal !!str `txt` into []string")]
    [DataRow("type: [[a]]\n", "line 1: cannot unmarshal !!seq into string")]
    [DataRow("shell: [a]\n", "line 1: cannot unmarshal !!seq into string")]
    [DataRow("top: true\n", "line 1: cannot unmarshal !!bool `true` into int")]
    [DataRow("no-color: 1\n", "line 1: cannot unmarshal !!int `1` into bool")]
    [DataRow("log-file:\n  a: b\n", "line 2: cannot unmarshal !!map into string")]
    [DataRow("style: x\n", "line 1: cannot unmarshal !!str `x` into app.Style")]
    [DataRow("style:\n  header:\n    hidden: maybe-not-at-all\n", "line 3: cannot unmarshal !!str `maybe-n...` into bool")]
    public void Load_ValueOfTheWrongType_IgnoresTheWholeFile(string text, string error)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = "no-unicode: true\n" + text;

        (GduOptions options, IReadOnlyList<string> messages) = Load(files, "--config-file=c.yaml");

        Assert.IsFalse(options.NoUnicode);
        string shifted = System.Text.RegularExpressions.Regex.Replace(error, @"line (\d+)", match => $"line {int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) + 1}");
        CollectionAssert.AreEqual(new[] { $"gdu: ignoring the config file: c.yaml: yaml: unmarshal errors:\n  {shifted}" }, messages.ToArray());
    }

    [TestMethod]
    [DataRow("just text\n", "line 1: cannot unmarshal !!str `just text` into app.Flags")]
    [DataRow("- a\n", "line 1: cannot unmarshal !!seq into app.Flags")]
    public void Load_DocumentNotAMapping_IgnoresTheFile(string text, string error)
    {
        FakeConfigFileSystem files = new();
        files.Files["x.yaml"] = text;

        (_, IReadOnlyList<string> messages) = Load(files, "--config-file", "x.yaml");

        CollectionAssert.AreEqual(new[] { $"gdu: ignoring the config file: x.yaml: yaml: unmarshal errors:\n  {error}" }, messages.ToArray());
    }

    [TestMethod]
    public void Load_FlowMappingWithUnknownKey_WarnsOfIt()
    {
        FakeConfigFileSystem files = new();
        files.Files["x.yaml"] = "a: {b: 1}\nweb: {listen: x, open-browser:}\n";

        (GduOptions options, IReadOnlyList<string> messages) = Load(files, "--config-file", "x.yaml");

        Assert.AreEqual("x", options.WebListen);
        CollectionAssert.AreEqual(new[] { "gdu: x.yaml: ignoring unknown settings: a (line 1)" }, messages.ToArray());
    }

    [TestMethod]
    public void Load_SyntaxError_IgnoresTheWholeFile()
    {
        FakeConfigFileSystem files = new();
        files.Files["c7.yaml"] = "a: [\n";

        (_, IReadOnlyList<string> messages) = Load(files, "--config-file", "c7.yaml");

        CollectionAssert.AreEqual(new[] { "gdu: ignoring the config file: c7.yaml: yaml: line 1: did not find expected node content" }, messages.ToArray());
    }

    [TestMethod]
    public void Load_EveryKind_LandsInItsField()
    {
        FakeConfigFileSystem files = new() { Home = "h" };
        files.Files[Path.Join("h", ".config", "gdu", "gdu.yaml")] =
            "# comment\nshow-item-count: on\nmin-size: 1_000\nlog-file: 'it''s'\nignore-dirs: []\nexclude-type:\n  - \"a\\tb\"\n  -\n" +
            "use-si-prefix: y\nweb:\n  listen: \":8080\"\n  open-browser: off\n  browser: ff\nchange-cwd: true\ndelete-in-background: True\n" +
            "delete-in-parallel: TRUE\nbrowse-parent-dirs: yes\nsorting: ~\ncleanup:\n  rules:\n  - name: x\n    size: 1\nstyle: {}\ntop: null\n";

        (GduOptions options, IReadOnlyList<string> messages) = Load(files);

        Assert.IsEmpty(messages);
        Assert.IsTrue(options.ShowItemCount && options.Si && options.ChangeCwd && options.DeleteInBackground && options.DeleteInParallel && options.BrowseParentDirs);
        Assert.AreEqual(1000L, options.MinSize);
        Assert.AreEqual("it's", options.LogFile);
        Assert.IsEmpty(options.IgnoreDirs);
        CollectionAssert.AreEqual(new[] { "a\tb", "" }, options.ExcludeType.ToArray());
        Assert.AreEqual(":8080 ff", options.WebListen + " " + options.WebBrowser);
        Assert.IsFalse(options.WebOpen);
        Assert.AreEqual(Path.Join("h", ".config", "gdu", "gdu.yaml"), options.ConfigFile);
    }

    [TestMethod]
    public void Load_SystemFileThenUserFile_UserOverridesAndBothReport()
    {
        FakeConfigFileSystem files = new() { SystemConfigPath = "/etc/gdu.yaml" };
        files.Files["/etc/gdu.yaml"] = "top: 1\nno-color: true\nx: 1\n";
        files.Files[Path.Join("home", ".gdu.yaml")] = "top: 2\ny: 2\n";

        (GduOptions options, IReadOnlyList<string> messages) = Load(files);

        Assert.AreEqual(2L, options.Top);
        Assert.IsTrue(options.NoColor);
        Assert.HasCount(2, messages);
    }

    [TestMethod]
    public void Load_UnreadableFilesAndNoHome_ReportEachErrorBeforeWarnings()
    {
        FakeConfigFileSystem files = new() { SystemConfigPath = "/etc/gdu.yaml", Home = null };
        files.Unreadable["/etc/gdu.yaml"] = "open /etc/gdu.yaml: permission denied";

        (_, IReadOnlyList<string> messages) = Load(files);

        CollectionAssert.AreEqual(
            new[] { "gdu: ignoring the config file: /etc/gdu.yaml: open /etc/gdu.yaml: permission denied", "gdu: ignoring the config file: $HOME is not defined" },
            messages.ToArray());
    }

    [TestMethod]
    public void Load_EmptyOrNullDocument_ChangesNothing()
    {
        FakeConfigFileSystem files = new();
        files.Files["a.yaml"] = "";
        files.Files["b.yaml"] = "---\n~\n";

        Assert.AreEqual(new GduOptions() with { ConfigFile = "a.yaml" }, Load(files, "--config-file=a.yaml").Options);
        Assert.AreEqual(new GduOptions() with { ConfigFile = "b.yaml" }, Load(files, "--config-file=b.yaml").Options);
    }
}
