using System.Text;

namespace Snip.Ignore;

/// <summary>The expected paths were measured on ripgrep 15.1.0 for Windows, except where a test says otherwise.</summary>
[TestClass]
public sealed class GitGlobalExcludesFileTests
{
    private static readonly string _work = Path.GetFullPath("/w");
    private static readonly string _home = Path.GetFullPath("/h");
    private static readonly string _xdg = Path.GetFullPath("/x");

    [TestMethod]
    [DataRow("/x", "/x/git/ignore", DisplayName = "XDG_CONFIG_HOME")]
    [DataRow("x", "/w/x/git/ignore", DisplayName = "A relative XDG_CONFIG_HOME starts at the working directory")]
    [DataRow(null, "/h/.config/git/ignore", DisplayName = "XDG_CONFIG_HOME not set")]
    [DataRow("", "/h/.config/git/ignore", DisplayName = "XDG_CONFIG_HOME empty")]
    public void Locate_WithoutGitConfiguration_IsGitIgnoreInTheConfigurationDirectory(string? xdgConfigHome, string expected)
    {
        string? path = GitGlobalExcludesFile.Locate(new FakeIgnoreFileSystem(), _work, _home, xdgConfigHome);

        AssertSamePath(expected, path);
    }

    [TestMethod]
    [DataRow("excludesFile = /a", "excludesFile = /b", "/a", DisplayName = "~/.gitconfig wins")]
    [DataRow("", "excludesFile = /b", "/b", DisplayName = "~/.gitconfig is empty")]
    [DataRow("[user]\nname = x", "excludesFile = /b", "/b", DisplayName = "~/.gitconfig without the setting")]
    [DataRow("excludesFile =", "excludesFile = /b", "/b", DisplayName = "~/.gitconfig with no value")]
    [DataRow("[user]\nname = x", "", "/x/git/ignore", DisplayName = "No setting anywhere")]
    public void Locate_WithTwoConfigurationFiles_TakesTheFirstWithTheSetting(string homeConfiguration, string xdgConfiguration, string expected)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem()
            .File("/h/.gitconfig", homeConfiguration)
            .File("/x/git/config", xdgConfiguration);

        string? path = GitGlobalExcludesFile.Locate(files, _work, _home, _xdg);

        AssertSamePath(expected, path);
    }

    [TestMethod]
    [DataRow(null, "/b", DisplayName = "Read when XDG_CONFIG_HOME is not set")]
    [DataRow("/x", "/x/git/ignore", DisplayName = "Not read when it is")]
    public void Locate_WithConfigurationInDotConfig_ReadsItOnlyWithoutXdgConfigHome(string? xdgConfigHome, string expected)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/h/.config/git/config", "[core]\nexcludesFile = /b\n");

        string? path = GitGlobalExcludesFile.Locate(files, _work, _home, xdgConfigHome);

        AssertSamePath(expected, path);
    }

    [TestMethod]
    [DataRow("[core]\nexcludesFile = ~/A\n", "/h/A", DisplayName = "A tilde is the home directory")]
    [DataRow("excludesFile = ~A\n", "/hA", DisplayName = "A tilde needs no separator after it")]
    [DataRow("excludesFile = A\n", "/w/A", DisplayName = "A relative path starts at the working directory")]
    [DataRow("excludesFile = $HOME/A\n", "/w/$HOME/A", DisplayName = "A variable is not expanded")]
    [DataRow("excludesFile = %(prefix)/A\n", "/w/%(prefix)/A", DisplayName = "git's prefix is not expanded")]
    [DataRow("excludesFile = \"/A\"\n", "/A", DisplayName = "Quotes are dropped")]
    [DataRow("excludesFile = \" /A \"\n", "/A", DisplayName = "Blanks inside the quotes are dropped")]
    [DataRow("excludesFile = \"/A\n", "/A", DisplayName = "An opening quote alone is dropped")]
    [DataRow("excludesFile = /A\"\n", "/A", DisplayName = "A closing quote alone is dropped")]
    [DataRow("excludesFile = \"\"\n", "/w/\"", DisplayName = "Empty quotes leave a quote")]
    [DataRow("excludesFile = '/A'\n", "/w/'/A'", DisplayName = "Single quotes are part of the path")]
    [DataRow("excludesFile = /A#c\n", "/A#c", DisplayName = "An attached # is part of the path")]
    [DataRow("excludesFile = /A;c\n", "/A;c", DisplayName = "An attached ; is part of the path")]
    [DataRow("\t excludesFile\t=\t /A  \t\n", "/A", DisplayName = "Blanks around the parts are dropped")]
    [DataRow("\vexcludesFile\f=\f/A\f\n", "/A", DisplayName = "Vertical tabs and form feeds are blanks")]
    [DataRow("excludesFile=/A", "/A", DisplayName = "No blanks and no final line end")]
    [DataRow("[core]\r\nexcludesFile = /A\r\n", "/A", DisplayName = "CRLF")]
    [DataRow("EXCLUDESFILE = /A\n", "/A", DisplayName = "The key's case does not matter")]
    [DataRow("[user]\nexcludesFile = /A\n", "/A", DisplayName = "The section does not matter")]
    [DataRow("excludesFile = /A\nexcludesFile = /B\n", "/A", DisplayName = "The first setting wins")]
    [DataRow("excludesFile = /s p\nexcludesFile = /B\n", "/B", DisplayName = "A setting that does not match is passed over")]
    [DataRow("excludesFile =\n/A\n", "/A", DisplayName = "The value may stand on the next line")]
    [DataRow("excludesFile\n= /A\n", "/A", DisplayName = "So may the equals sign")]
    [DataRow("excludesFile = \"\n/A\n\"\n", "/A", DisplayName = "Quotes may span lines")]
    [DataRow("excludesFile = \"\n# a b\n", "/w/\"", DisplayName = "A quote before a line that does not fit is the path")]
    [DataRow("excludesFile = /\u00e9\u20ac\n", "/\u00e9\u20ac", DisplayName = "The path is UTF-8")]
    public void Locate_WithSetting_IsItsExpandedPath(string configuration, string expected)
    {
        string? path = Locate(Encoding.UTF8.GetBytes(configuration));

        AssertSamePath(expected, path);
    }

    [TestMethod]
    [DataRow("excludesFile = /s p\n", DisplayName = "A space in the path")]
    [DataRow("excludesFile = \"/s p\"\n", DisplayName = "A space in a quoted path")]
    [DataRow("excludesFile = /A # c\n", DisplayName = "A # comment after the path")]
    [DataRow("excludesFile = /A ; c\n", DisplayName = "A ; comment after the path")]
    [DataRow("[core] excludesFile = /A\n", DisplayName = "The section on the same line")]
    [DataRow("# excludesFile = /A\n", DisplayName = "A commented line")]
    [DataRow("excludesFileX = /A\n", DisplayName = "A longer key")]
    [DataRow("core.excludesFile = /A\n", DisplayName = "A dotted key")]
    [DataRow("excludesFile = = /A\n", DisplayName = "Two equals signs")]
    [DataRow("excludesFile\n", DisplayName = "No equals sign")]
    [DataRow("[core]\rexcludesFile = /A\r", DisplayName = "A carriage return does not end a line")]
    [DataRow("\ufeffexcludesFile = /A\n", DisplayName = "A byte order mark before the key")]
    [DataRow("\u00a0excludesFile = /A\n", DisplayName = "A no-break space is not a blank")]
    [DataRow("[include]\npath = /inc\n", DisplayName = "An include is not followed")]
    public void Locate_WithoutRecognisedSetting_IsTheDefault(string configuration)
    {
        string? path = Locate(Encoding.UTF8.GetBytes(configuration));

        AssertSamePath("/x/git/ignore", path);
    }

    [TestMethod]
    [DataRow("excludesFile = /A\u00e9\nexcludesFile = /B\n", "/x/git/ignore", DisplayName = "In the path: the whole file is passed over")]
    [DataRow("name = \u00e9\nexcludesFile = /A\n", "/A", DisplayName = "Elsewhere: no harm")]
    public void Locate_WithBytesThatAreNotUtf8_MindsThemOnlyInThePath(string latin1Configuration, string expected)
    {
        string? path = Locate(Encoding.Latin1.GetBytes(latin1Configuration));

        AssertSamePath(expected, path);
    }

    [TestMethod]
    public void Locate_WithSeveralTildes_ReplacesEachOne()
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/x/git/config", "excludesFile = q/~/x~y/A\n");

        string? path = GitGlobalExcludesFile.Locate(files, _work, "hh", _xdg);

        AssertSamePath("/w/q/hh/xhhy/A", path);
    }

    [TestMethod]
    public void Locate_WithUnreadableConfiguration_TreatsItAsAbsent()
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem()
            .Unreadable("/h/.gitconfig", new UnauthorizedAccessException())
            .Unreadable("/x/git/config", new IOException());

        string? path = GitGlobalExcludesFile.Locate(files, _work, _home, _xdg);

        AssertSamePath("/x/git/ignore", path);
    }

    /// <summary>Snip's own choice, not measured: on Windows ripgrep always finds a home directory.</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void Locate_WithoutHomeDirectory_LooksOnlyInXdgConfigHome(string? homeDirectory)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/x/git/config", "excludesFile = ~/A\n");

        string? path = GitGlobalExcludesFile.Locate(files, _work, homeDirectory, _xdg);

        AssertSamePath("/w/~/A", path);
    }

    /// <summary>Snip's own choice, not measured: on Windows ripgrep always finds a home directory.</summary>
    [TestMethod]
    public void Locate_WithoutAnyDirectory_IsNull()
    {
        string? path = GitGlobalExcludesFile.Locate(new FakeIgnoreFileSystem(), _work, homeDirectory: null, xdgConfigHome: null);

        Assert.IsNull(path);
    }

    private static string? Locate(byte[] homeConfiguration) => GitGlobalExcludesFile.Locate(
        new FakeIgnoreFileSystem().File("/h/.gitconfig", homeConfiguration), _work, _home, _xdg);

    /// <summary>Compares full paths, so that <c>/w/a</c> can be written on every platform.</summary>
    private static void AssertSamePath(string expected, string? actual)
    {
        Assert.IsNotNull(actual);
        Assert.AreEqual(Path.GetFullPath(expected), Path.GetFullPath(actual));
    }
}
