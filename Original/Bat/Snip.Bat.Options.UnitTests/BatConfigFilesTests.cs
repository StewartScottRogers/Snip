namespace Snip.Bat.Options;

/// <summary>The config file for every user and the user's own. Each outcome was measured on 2026-12-23 with the pinned bat 0.27.0
/// (Linux x64) and its real <c>/etc/bat/config</c> in a container.</summary>
[TestClass]
public sealed class BatConfigFilesTests
{
    private const string SystemFile = "system";
    private const string UserFile = "user";
    private const string ByteOrderMark = "\uFEFF";
    private const string Usage = "Usage: bat [OPTIONS] [FILE]...\n       bat <COMMAND>\n";

    private readonly Dictionary<string, string> texts = [];
    private readonly Dictionary<string, string?> links = [];
    private readonly Dictionary<string, string> variables = new() { ["BAT_CONFIG_PATH"] = UserFile };
    private readonly List<string> read = [];

    [TestMethod]
    public void Parse_BothFiles_TakesTheSystemsOptionsThenTheUsers()
    {
        texts[SystemFile] = "--theme=GitHub --tabs=2";
        texts[UserFile] = "--theme=Nord";

        BatOptions options = ParseOptions();

        Assert.AreEqual("Nord", options.Theme);
        Assert.AreEqual(2UL, options.Tabs);
        CollectionAssert.AreEqual(new[] { SystemFile, UserFile }, read);
    }

    [TestMethod]
    [DataRow("--theme=GitHub", null, "GitHub")]
    [DataRow("--theme=GitHub", "", "GitHub")]
    [DataRow(null, "--theme=Nord", "Nord")]
    [DataRow("", "--theme=Nord", "Nord")]
    [DataRow(ByteOrderMark, "--theme=Nord", "Nord")]
    [DataRow(null, null, null)]
    [DataRow(ByteOrderMark + "--theme=GitHub\n", ByteOrderMark, "GitHub")]
    [DataRow("--theme=GitHub", ByteOrderMark + "--theme=Nord", "Nord")]
    [DataRow(null, ByteOrderMark + "--theme=Nord", "Nord")]
    [DataRow(ByteOrderMark + "# note\r\n\r\n--theme=GitHub\r\n", null, "GitHub")]
    [DataRow("--theme=GitHub", "--no-config", "GitHub")]
    public void Parse_OneFileMissingEmptyOrMarked_TakesTheOther(string? system, string? user, string? theme)
    {
        SetTexts(system, user);

        BatOptions options = ParseOptions();

        Assert.AreEqual(theme, options.Theme);
        CollectionAssert.AreEqual(new[] { "a.txt" }, options.Files.ToArray());
    }

    [TestMethod]
    [DataRow(ByteOrderMark + ByteOrderMark + "-n", DisplayName = "second mark")]
    [DataRow("\n" + ByteOrderMark + "-n", DisplayName = "mark on the second line")]
    public void Parse_ByteOrderMarkElsewhere_StaysInTheArgument(string system)
    {
        texts[SystemFile] = system;

        CollectionAssert.AreEqual(new[] { ByteOrderMark + "-n", "a.txt" }, ParseOptions().Files.ToArray());
    }

    [TestMethod]
    [DataRow(UserFile, SystemFile, DisplayName = "the user's file is a link")]
    [DataRow(SystemFile, UserFile, DisplayName = "the system's file is a link")]
    public void Parse_BothPathsLeadToOneFile_ReadsItOnce(string link, string target)
    {
        SetTexts("--list-languages", "--list-languages");
        links[link] = target;

        Assert.IsNull(Parse("a.txt").ErrorMessage);
        CollectionAssert.AreEqual(new[] { SystemFile }, read);
    }

    [TestMethod]
    [DataRow(SystemFile, true)]
    [DataRow(UserFile, false)]
    public void Parse_PathsThatCannotBeResolved_AreComparedAsGiven(string userFile, bool once)
    {
        SetTexts("--list-languages", "--list-languages");
        links[SystemFile] = null;
        links[UserFile] = null;
        variables["BAT_CONFIG_PATH"] = userFile;

        string? error = Parse("a.txt").ErrorMessage;

        Assert.AreEqual(once ? null : "error: the argument '--list-languages' cannot be used multiple times\n\n" + Usage, error);
    }

    [TestMethod]
    [DataRow("--no-config", null)]
    [DataRow("a.txt", "")]
    [DataRow("a.txt", "--theme=Nord")]
    public void Parse_NoConfigOrBatOpts_ReadsNeitherFile(string argument, string? batOpts)
    {
        SetTexts("--bogus", "--bogus");
        if (batOpts is not null)
        {
            variables["BAT_OPTS"] = batOpts;
        }

        Assert.IsNull(Parse(argument).ErrorMessage);
        Assert.IsEmpty(read);
    }

    [TestMethod]
    public void Parse_ByteOrderMarkInBatOpts_StaysInTheArgument()
    {
        variables["BAT_OPTS"] = ByteOrderMark + "-n";

        CollectionAssert.AreEqual(new[] { ByteOrderMark + "-n", "a.txt" }, ParseOptions().Files.ToArray());
    }

    [TestMethod]
    [DataRow("--bogus", "-n", "--bogus")]
    [DataRow("--bogus", "--nonsense", "--bogus")]
    [DataRow("", "--nonsense", "--nonsense")]
    public void Parse_BadOption_IsNamedWithoutItsFile(string system, string user, string named)
    {
        SetTexts(system, user);

        BatOptionsParseResult result = Parse("a.txt");

        Assert.AreEqual($"error: unexpected argument '{named}' found\n\n  tip: to pass '{named}' as a value, use '-- {named}'\n\n{Usage}", result.ErrorMessage);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    [DataRow("--style 'x", "-n")]
    [DataRow("--theme='x", "y'")]
    public void Parse_QuoteLeftOpenInTheSystemsFile_IsNotClosedByTheUsers(string system, string user)
    {
        SetTexts(system, user);

        BatOptionsParseResult result = Parse("a.txt");

        Assert.AreEqual(BatOptionsParser.ConfigParseError, result.ErrorMessage);
        Assert.AreEqual(1, result.ExitCode);
    }

    private void SetTexts(string? system, string? user)
    {
        foreach ((string path, string? text) in new[] { (SystemFile, system), (UserFile, user) })
        {
            if (text is not null)
            {
                texts[path] = text;
            }
        }
    }

    private BatOptions ParseOptions()
    {
        BatOptionsParseResult result = Parse("a.txt");
        Assert.IsNull(result.ErrorMessage, result.ErrorMessage);
        return result.Options!;
    }

    private BatOptionsParseResult Parse(string argument) =>
        BatOptionsParser.Parse("bat", [argument], name => variables.GetValueOrDefault(name), new BatConfigFiles(SystemFile, "home", ReadText, path => links.GetValueOrDefault(path, path)));

    private string? ReadText(string path)
    {
        read.Add(path);
        return texts.GetValueOrDefault(path);
    }
}
