namespace Snip.Gdu.Options;

/// <summary>What <c>--write-config</c> writes, each text measured from gdu 6.0.0.</summary>
[TestClass]
public sealed class GduConfigFileTextTests
{
    private const string UserFile =
        "# my comment\nno-color: true # why\nbogus: 3\nstyle:\n  footer:\n    text-color: red\n    background-color: \"#2479D0\"\n  odd: 1\nsorting:\n  by: name\n"
        + "log-file:\nweb:\n  open-browser: true\nignore-dirs:\ncleanup:\n  exclude: [a, \"b c\"]\n  rules:\n    - category: cache\n      dir: x*\n"
        + "      markers: [p, q]\n    - path: ~/t\n      foo: 1\n";

    private static string Saved(FakeConfigFileSystem files, params string[] arguments)
    {
        GduCommandLineResult result = GduCommandLine.Parse(["--config-file", "c.yaml", .. arguments], files);
        return result.FormatConfigFile(result.Options!);
    }

    private static string SavedOver(string userFile, params string[] arguments)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = userFile;
        return Saved(files, arguments);
    }

    [TestMethod]
    [DataRow("{}\n")]
    [DataRow("non-interactive: true\nno-progress: true\n", "-np")]
    [DataRow("log-file: l.txt\nignore-dirs:\n    - /a\n    - /b\nweb:\n    listen: x\n    open-browser: false\n", "-l", "l.txt", "-i", "/a,/b", "--web-listen", "x", "--web-open=false")]
    [DataRow("max-cores: -3\ntop: 2\n", "--top", "2", "-m", "-3")]
    [DataRow("{}\n", "--min-size", "1", "--max-age", "7d", "--min-age", "1d", "--since", "2020-01-01", "--until", "2030-01-01", "--db", "x", "-r", "-o", "y", "--output-attrs", "name", "-f", "z")]
    [DataRow("{}\n", "-d", "--web", "--write-config")]
    public void FormatConfigFile_NoUserFile_HoldsWhatTheCommandLineChangedExceptForOneRun(string expected, params string[] arguments)
    {
        Assert.AreEqual(expected, Saved(new FakeConfigFileSystem(), arguments));
    }

    [TestMethod]
    public void FormatConfigFile_UserFile_KeepsItsSettingsButNotItsCommentsOrUnknownKeys()
    {
        const string Expected =
            "style:\n    footer:\n        text-color: red\n        background-color: '#2479D0'\nsorting:\n    by: name\nlog-file: /dev/null\nignore-dirs: []\n"
            + "no-color: true\nnon-interactive: true\nno-progress: true\nweb:\n    open-browser: true\ncleanup:\n    exclude:\n        - a\n        - b c\n    rules:\n"
            + "        - category: cache\n          confidence: \"\"\n          dir: x*\n          file: \"\"\n          path: \"\"\n          under: \"\"\n"
            + "          markers:\n            - p\n            - q\n          hint: \"\"\n"
            + "        - category: \"\"\n          confidence: \"\"\n          dir: \"\"\n          file: \"\"\n          path: ~/t\n          under: \"\"\n"
            + "          markers: []\n          hint: \"\"\n";

        string saved = SavedOver(UserFile, "-np");

        Assert.AreEqual(Expected, saved);
        Assert.AreEqual(Expected, SavedOver(saved, "-np"));
    }

    [TestMethod]
    public void FormatConfigFile_SettingOfOneRunInTheUserFile_IsSavedWithTheNewValue()
    {
        Assert.AreEqual("top: 0\nmax-age: 100y\nmin-size: 5\n", SavedOver("min-size: 3\nmax-age: 100y\ntop: 0\n", "--min-size", "5"));
    }

    [TestMethod]
    public void FormatConfigFile_SystemFile_IsNotCopiedIntoTheUserFile()
    {
        FakeConfigFileSystem files = new() { SystemConfigPath = "/etc/gdu.yaml" };
        files.Files["/etc/gdu.yaml"] = "no-color: true\ntop: 3\nstyle: {marked: {text-color: x}}\n";

        Assert.AreEqual("top: 4\n", Saved(files, "--top", "4", "--no-color"));
        Assert.AreEqual("no-color: false\n", Saved(files, "--no-color=false"));
    }

    [TestMethod]
    public void FormatConfigFile_UserFileThatDoesNotParse_IsReplaced()
    {
        Assert.AreEqual("no-progress: true\n", SavedOver("no-color: [\n", "-p"));
    }

    [TestMethod]
    public void FormatConfigFile_NullOptions_Throws()
    {
        GduCommandLineResult result = GduCommandLine.Parse([], new FakeConfigFileSystem());

        Assert.ThrowsExactly<ArgumentNullException>(() => result.FormatConfigFile(null!));
    }
}
