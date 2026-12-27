using System.Runtime.InteropServices;
using Snip.UserSettings;

namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduConfigLoaderTests
{
    private static (GduOptions Options, IReadOnlyList<string> Messages) Load(FakeConfigFileSystem files, params string[] arguments)
    {
        GduConfigLoad config = new GduConfigLoader(files).Load(arguments);
        return (config.Options, new GduCommandLineResult(config.Options, null, config).ConfigMessages);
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
    [DataRow("top: 1e30\n", "line 1: cannot unmarshal !!float `1e30` into int")]
    [DataRow("top: 9.3e18\n", "line 1: cannot unmarshal !!float `9.3e18` into int")]
    [DataRow("top: .inf\n", "line 1: cannot unmarshal !!float `.inf` into int")]
    [DataRow("top: .NaN\n", "line 1: cannot unmarshal !!float `.NaN` into int")]
    [DataRow("top: 1e400\n", "line 1: cannot unmarshal !!str `1e400` into int")]
    [DataRow("top: 1e\n", "line 1: cannot unmarshal !!str `1e` into int")]
    [DataRow("top: +\n", "line 1: cannot unmarshal !!str `+` into int")]
    [DataRow("top: 10000000000000000000\n", "line 1: cannot unmarshal !!int `1000000...` into int")]
    [DataRow("top: 2024-01-01\n", "line 1: cannot unmarshal !!timestamp `2024-01-01` into int")]
    [DataRow("no-color: 2024-01-01\n", "line 1: cannot unmarshal !!timestamp `2024-01-01` into bool")]
    [DataRow("top: 2024-01-01T10:00:00Z\n", "line 1: cannot unmarshal !!timestamp `2024-01...` into int")]
    [DataRow("top: 2024-1-1\n", "line 1: cannot unmarshal !!timestamp `2024-1-1` into int")]
    [DataRow("top: 2024-1-2 3:4:5\n", "line 1: cannot unmarshal !!timestamp `2024-1-...` into int")]
    [DataRow("top: 2024-01-01t1:2:3.5+01:00\n", "line 1: cannot unmarshal !!timestamp `2024-01...` into int")]
    [DataRow("top: 2024-01-01T10:00:00.5Z\n", "line 1: cannot unmarshal !!timestamp `2024-01...` into int")]
    [DataRow("top: 2024-01-01T10:00:00,5Z\n", "line 1: cannot unmarshal !!timestamp `2024-01...` into int")]
    [DataRow("top: 2024-01-01 10:00:00.123\n", "line 1: cannot unmarshal !!timestamp `2024-01...` into int")]
    [DataRow("top: 0002-01-01\n", "line 1: cannot unmarshal !!timestamp `0002-01-01` into int")]
    [DataRow("top: 2024-02-30\n", "line 1: cannot unmarshal !!str `2024-02-30` into int")]
    [DataRow("top: 2024-01-01T25:00:00Z\n", "line 1: cannot unmarshal !!str `2024-01...` into int")]
    [DataRow("top: 2024-01-01T10:00:00\n", "line 1: cannot unmarshal !!str `2024-01...` into int")]
    [DataRow("top: 2024-01-01 10:00:00Z\n", "line 1: cannot unmarshal !!str `2024-01...` into int")]
    [DataRow("top: 2024-1-1x\n", "line 1: cannot unmarshal !!str `2024-1-1x` into int")]
    [DataRow("top: 2024-001-01\n", "line 1: cannot unmarshal !!str `2024-00...` into int")]
    [DataRow("type: [a: b]\n", "line 1: cannot unmarshal !!map into string")]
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
        CollectionAssert.AreEqual($"gdu: ignoring the config file: c.yaml: yaml: unmarshal errors:\n  {shifted}".Split('\n'), messages.ToArray());
    }

    [TestMethod]
    [DataRow("just text\n", "line 1: cannot unmarshal !!str `just text` into app.Flags")]
    [DataRow("- a\n", "line 1: cannot unmarshal !!seq into app.Flags")]
    public void Load_DocumentNotAMapping_IgnoresTheFile(string text, string error)
    {
        FakeConfigFileSystem files = new();
        files.Files["x.yaml"] = text;

        (_, IReadOnlyList<string> messages) = Load(files, "--config-file", "x.yaml");

        CollectionAssert.AreEqual($"gdu: ignoring the config file: x.yaml: yaml: unmarshal errors:\n  {error}".Split('\n'), messages.ToArray());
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

    // Measured: gdu 6.0.0 accepts each of these values for an int and warns of nothing.
    [TestMethod]
    [DataRow("1.5", 1L)]
    [DataRow("-1.5", -1L)]
    [DataRow("1.", 1L)]
    [DataRow(".5", 0L)]
    [DataRow("1e3", 1000L)]
    [DataRow("-1e30", long.MinValue)]
    [DataRow("-.Inf", long.MinValue)]
    [DataRow("-10000000000000000000", long.MinValue)]
    [DataRow("0x1_F", 31L)]
    [DataRow("+0b1", 1L)]
    [DataRow("0o17", 15L)]
    [DataRow("017", 15L)]
    [DataRow("20240101", 20240101L)]
    public void Load_IntFromAFloatOrGoInteger_DecodesAsYamlV3(string value, long expected)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = $"top: {value}\n";

        (GduOptions options, IReadOnlyList<string> messages) = Load(files, "--config-file=c.yaml");

        Assert.IsEmpty(messages);
        Assert.AreEqual(expected, options.Top);
    }

    // Measured: gdu 6.0.0 on x64 and on arm64 (emulated) with each written back by --write-config.
    [TestMethod]
    [DataRow(9223372036854775808.0, Architecture.X64, long.MinValue)]
    [DataRow(9223372036854775808.0, Architecture.Arm64, long.MaxValue)]
    [DataRow(-1e30, Architecture.X64, long.MinValue)]
    [DataRow(-1e30, Architecture.Arm64, long.MinValue)]
    [DataRow(2.9, Architecture.Arm64, 2L)]
    public void TruncateFloat_ConvertsAsGoDoesOnTheProcessor(double value, Architecture architecture, long expected) =>
        Assert.AreEqual(expected, GduYamlDecoder.TruncateFloat(value, architecture));

    [TestMethod]
    public void Load_IntFromAFloatOfTwoToThe63_IsTheProcessorsConversion()
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = "top: 9223372036854775808.0\n";

        (GduOptions options, _) = Load(files, "--config-file=c.yaml");

        Assert.AreEqual(RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? long.MaxValue : long.MinValue, options.Top);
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

        CollectionAssert.AreEqual(new[] { $"gdu: {options.ConfigFile}: ignoring unknown settings: name (line 21), size (line 22)" }, messages.ToArray());
        Assert.IsTrue(options.ShowItemCount && options.Si && options.ChangeCwd && options.DeleteInBackground && options.DeleteInParallel && options.BrowseParentDirs);
        Assert.AreEqual(1000L, options.MinSize);
        Assert.AreEqual("it's", options.LogFile);
        Assert.IsEmpty(options.IgnoreDirs);
        CollectionAssert.AreEqual(new[] { "a\tb" }, options.ExcludeType.ToArray());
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
    public void Load_NoHomeAndNoErrorText_ReportsAnEmptyReason()
    {
        FakeConfigFileSystem files = new() { Home = null, HomeError = null };

        (_, IReadOnlyList<string> messages) = Load(files);

        CollectionAssert.AreEqual(new[] { "gdu: ignoring the config file: " }, messages.ToArray());
    }

    [TestMethod]
    public void Load_FlowMappingAsTheDocument_AppliesIt()
    {
        FakeConfigFileSystem files = new();
        files.Files["f.yaml"] = "{top: 4, no-color: true}\n";

        (GduOptions options, IReadOnlyList<string> messages) = Load(files, "--config-file", "f.yaml");

        Assert.IsEmpty(messages);
        Assert.AreEqual(4L, options.Top);
        Assert.IsTrue(options.NoColor);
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

    // Measured: null leaves a bool, a number or a string as it was, empties a list, and is left out of one.
    [TestMethod]
    public void Load_NullValues_KeepTheDefaultsAndEmptyTheLists()
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = "log-file: ~\ntop:\ntype: [a, ~, b, null, \"\"]\nignore-dirs: ~\nstyle: {header: {text-color: ~}}\ncleanup: {rules: ~, exclude: ~}\n";

        (GduOptions options, IReadOnlyList<string> messages) = Load(files, "--config-file", "c.yaml");

        Assert.IsEmpty(messages);
        Assert.AreEqual("/dev/null", options.LogFile);
        CollectionAssert.AreEqual(new[] { "a", "b", "" }, options.Type.ToArray());
        Assert.IsEmpty(options.IgnoreDirs);
    }

    [TestMethod]
    [DataRow("cleanup: 3", "line 1: cannot unmarshal !!int `3` into app.CleanupConfig")]
    [DataRow("cleanup: {exclude: a}", "line 1: cannot unmarshal !!str `a` into []string")]
    [DataRow("cleanup: {rules: {a: b}}", "line 1: cannot unmarshal !!map into []app.CleanupRule")]
    [DataRow("cleanup: {rules: [3]}", "line 1: cannot unmarshal !!int `3` into app.CleanupRule")]
    [DataRow("cleanup: {rules: [{dir: [a]}, {dirr: x, markers: {a: 1}}]}", "line 1: cannot unmarshal !!seq into string\n  line 1: cannot unmarshal !!map into []string")]
    [DataRow("cleanup: {rules: [{dir: a, dir: b}]}", "line 1: mapping key \"dir\" already defined at line 1")]
    [DataRow("cleanup: {rules: [{dir: a, dir: b}], rules: []}", "line 1: mapping key \"rules\" already defined at line 1")]
    [DataRow("top: x\ntop: 2\ntop: 3", "line 2: mapping key \"top\" already defined at line 1\n  line 3: mapping key \"top\" already defined at line 1\n  line 3: mapping key \"top\" already defined at line 2")]
    public void Load_BadCleanupOrRepeatedKey_GivesEveryErrorOfYamlV3(string text, string errors)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = text + "\n";

        (_, IReadOnlyList<string> messages) = Load(files, "--config-file", "c.yaml");

        CollectionAssert.AreEqual($"gdu: ignoring the config file: c.yaml: yaml: unmarshal errors:\n  {errors}".Split('\n'), messages.ToArray());
    }

    [TestMethod]
    [DataRow(false, "home/.gdu.yaml")]
    [DataRow(true, "home/.config/gdu/gdu.yaml")]
    public void FindDefaultConfigFile_Home_IsTheConfigDirectorysFileOnlyWhenItExists(bool exists, string expected)
    {
        FakeConfigFileSystem files = new();
        if (exists)
        {
            files.Files[Path.Join("home", ".config", "gdu", "gdu.yaml")] = "";
        }

        string path = GduCommandLine.FindDefaultConfigFile(files, out string? error);

        Assert.AreEqual(expected, path.Replace('\\', '/'));
        Assert.IsNull(error);
        Assert.ThrowsExactly<ArgumentNullException>(() => GduCommandLine.FindDefaultConfigFile(null!, out _));
    }

    [TestMethod]
    [DataRow("no-prefix: true\n")]
    [DataRow("no-prefix: [\n")]
    public void Load_UserSettingsAreIgnored_ReadsOnlyTheFileTheArgumentsName(string text)
    {
        FakeConfigFileSystem files = new() { SystemConfigPath = "/etc/gdu.yaml" };
        files.Files["/etc/gdu.yaml"] = text;
        files.Files[Path.Join("home", ".gdu.yaml")] = text;
        files.Files["named.yaml"] = "top: 3\n";

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        (GduOptions unnamed, IReadOnlyList<string> messages) = Load(files);
        (GduOptions named, _) = Load(files, "--config-file", "named.yaml");

        Assert.IsFalse(unnamed.NoPrefix);
        Assert.IsEmpty(messages);
        Assert.IsFalse(named.NoPrefix);
        Assert.AreEqual(3, named.Top);
    }

    [TestMethod]
    public void Load_NoHomeDirectoryWhileUserSettingsAreIgnored_IsNoError()
    {
        using IDisposable ignoring = UserSettingsGate.StartIgnoring();

        Assert.IsEmpty(Load(new FakeConfigFileSystem { Home = null }).Messages);
    }
}
