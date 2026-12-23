namespace Snip.Bat;

/// <summary><c>--set-terminal-title</c>. Each output was measured on 2026-12-22 with the pinned bat 0.27.0 (Windows x64),
/// output to a pipe; the fake pager marks what goes through it with <c>&lt;</c> and <c>&gt;</c>.</summary>
public sealed partial class BatCommandTests
{
    [TestMethod]
    public void Run_SetTerminalTitleWhenPaging_WritesTheTitleBeforeThePagedContent()
    {
        BatTestSystem system = new();
        system.Files["b.txt"] = "q"u8.ToArray();

        BatRunResult result = system.Run("--paging=always", "--set-terminal-title", "a.txt", "b.txt");

        Assert.AreEqual(new BatRunResult(0, "\u001b]0;bat: a.txt, b.txt\u0007<a\nb\nq>", string.Empty), result);
    }

    [TestMethod]
    [DataRow("--pager=", "a\nb\n", DisplayName = "no pager")]
    [DataRow("--pager=builtin", "", DisplayName = "builtin pager")]
    public void Run_SetTerminalTitleWithoutAPagerProgram_StillWritesTheTitle(string pager, string content)
    {
        BatRunResult result = new BatTestSystem().Run("--paging=always", pager, "--set-terminal-title", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "\u001b]0;bat: a.txt\u0007" + content, string.Empty), result);
    }

    [TestMethod]
    public void Run_SetTerminalTitleWithControlCharactersInAName_MakesThemVisible()
    {
        BatRunResult result = new BatTestSystem().Run(
            "--paging=always", "--set-terminal-title", "--file-name", "x\u001b\u0007\u007f\t\u0085é", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "\u001b]0;bat: x^[^G^?\t\\u{85}é\u0007" + PagedFixture, string.Empty), result);
    }

    [TestMethod]
    public void Run_SetTerminalTitleWithStandardInput_CallsItStdin()
    {
        BatRunResult result = new BatTestSystem { StandardInput = "q" }.Run("--paging=always", "--set-terminal-title", "-", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "\u001b]0;bat: STDIN, a.txt\u0007<qa\nb\n>", string.Empty), result);
    }

    [TestMethod]
    public void Run_SetTerminalTitleWithListLanguages_CallsTheListReader()
    {
        BatRunResult result = new BatTestSystem().Run("--paging=always", "--set-terminal-title", "-L", "-r", "1:1");

        Assert.AreEqual(new BatRunResult(0, "\u001b]0;bat: READER\u0007<ActionScript:as\n>", string.Empty), result);
    }

    [TestMethod]
    [DataRow("missing.txt", "a.txt", "'missing.txt': No such file or directory (os error 2)")]
    [DataRow("missing.txt", null, "'missing.txt': No such file or directory (os error 2)")]
    [DataRow("--pager=bat", "a.txt", "Use of bat as a pager is disallowed in order to avoid infinite recursion problems")]
    public void Run_SetTerminalTitleWhenTheRunFails_WritesTheTitleFirst(string first, string? second, string message)
    {
        string[] arguments = second is null ? [first] : [first, second];

        BatRunResult result = new BatTestSystem().Run(["--paging=always", "--set-terminal-title", .. arguments]);

        string title = string.Join(", ", arguments.Where(argument => !argument.StartsWith('-')));
        Assert.AreEqual(1, result.ExitCode);
        StringAssert.StartsWith(result.Output, $"\u001b]0;bat: {title}\u0007");
        Assert.AreEqual(BatRunResult.ErrorPrefix + message + "\n", result.Error);
    }

    [TestMethod]
    [DataRow("--paging=auto a.txt")]
    [DataRow("--paging=never a.txt")]
    [DataRow("--paging=always -pp a.txt")]
    [DataRow("--paging=always --list-themes")]
    [DataRow("--paging=always --config-dir")]
    [DataRow("--paging=always -h")]
    public void Run_SetTerminalTitleWithPagingOffOrAnotherListing_WritesNoTitle(string arguments)
    {
        BatRunResult result = new BatTestSystem().Run(["--set-terminal-title", .. arguments.Split(' ')]);

        Assert.AreEqual(0, result.ExitCode);
        Assert.DoesNotContain("\u001b]0;", result.Output);
    }
}
