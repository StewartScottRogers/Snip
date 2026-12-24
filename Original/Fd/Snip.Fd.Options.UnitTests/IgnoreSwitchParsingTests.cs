namespace Snip.Fd.Options;

/// <summary>The switches for hidden entries and ignore files, and those that undo them, measured on fd 10.5.2.</summary>
[TestClass]
public sealed class IgnoreSwitchParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    private static FdParseResult Parse(params string[] arguments) => FdCommandLineParser.Parse(arguments, "fd", unix: true);

    [TestMethod]
    [DataRow("--no-hidden", "")]
    [DataRow("--ignore", "")]
    [DataRow("-H --no-hidden", "")]
    [DataRow("--no-hidden -H", "hidden")]
    [DataRow("-I --ignore", "")]
    [DataRow("--ignore -I", "no-ignore")]
    [DataRow("-u", "hidden no-ignore")]
    [DataRow("-uuu", "hidden no-ignore")]
    [DataRow("--unrestricted --unrestricted", "hidden no-ignore")]
    [DataRow("-u --no-hidden", "no-ignore")]
    [DataRow("--no-hidden -u", "no-ignore")]
    [DataRow("-u --ignore", "hidden")]
    [DataRow("--ignore -u", "hidden")]
    [DataRow("--no-hidden -uH", "hidden no-ignore")]
    [DataRow("--no-ignore-vcs", "no-ignore-vcs")]
    [DataRow("--no-ignore-vcs --ignore-vcs", "")]
    [DataRow("--ignore-vcs --no-ignore-vcs", "no-ignore-vcs")]
    [DataRow("--no-require-git", "no-require-git")]
    [DataRow("--no-require-git --require-git", "")]
    [DataRow("--require-git --no-require-git", "no-require-git")]
    [DataRow("--no-ignore-parent", "no-ignore-parent")]
    [DataRow("--no-ignore-parent --ignore-parent", "")]
    [DataRow("--ignore-parent --no-ignore-parent", "no-ignore-parent")]
    [DataRow("--no-global-ignore-file --no-global-ignore-file", "no-global-ignore-file")]
    public void Parse_SwitchesInOrder_LeaveOnTheseEffects(string commandLine, string expected)
    {
        FdOptions options = Parse(commandLine.Split(' ')).Options!;

        (string Name, bool On)[] effects =
        [
            ("hidden", options.Hidden),
            ("no-ignore", options.NoIgnore),
            ("no-ignore-vcs", options.NoIgnoreVcs),
            ("no-require-git", options.NoRequireGit),
            ("no-ignore-parent", options.NoIgnoreParent),
            ("no-global-ignore-file", options.NoGlobalIgnoreFile),
        ];
        Assert.AreEqual(expected, string.Join(' ', effects.Where(effect => effect.On).Select(effect => effect.Name)));
    }

    [TestMethod]
    [DataRow("--unrestricted")]
    [DataRow("--no-hidden")]
    [DataRow("--ignore")]
    [DataRow("--no-ignore-vcs")]
    [DataRow("--ignore-vcs")]
    [DataRow("--no-require-git")]
    [DataRow("--require-git")]
    [DataRow("--no-ignore-parent")]
    [DataRow("--ignore-parent")]
    [DataRow("--no-global-ignore-file")]
    public void Parse_SwitchGivenAValue_IsRefused(string name)
    {
        FdParseResult result = Parse(name + "=x");

        Assert.AreEqual(
            $"error: unexpected value 'x' for '{name}' found; no more were expected\n\nUsage: fd {name} [pattern] [path]..." + Footer,
            result.ErrorText);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    [DataRow("-uH --nope", "--nope", "--ignore", "--unrestricted --hidden [pattern] [path]...")]
    [DataRow("-H --no-hidden --nope", "--nope", "--ignore", "[OPTIONS] [pattern] [path]...")]
    [DataRow("-u --no-hidden --nope", "--nope", "--ignore", "--unrestricted [pattern] [path]...")]
    [DataRow("--ignore-vcs --no-ignore-vcs --nope", "--nope", "--ignore", "--no-ignore-vcs [pattern] [path]...")]
    [DataRow("--no-require-git --require-git --nope", "--nope", "--ignore", "[OPTIONS] [pattern] [path]...")]
    [DataRow("--no-global-ignore-file --nope", "--nope", "--ignore", "[OPTIONS] [pattern] [path]...")]
    [DataRow("--no-global-ignore-file -H --nope", "--nope", "--ignore", "--hidden [pattern] [path]...")]
    [DataRow("--no-global", "--no-global", "--no-global-ignore-file", "[OPTIONS] [pattern] [path]...")]
    [DataRow("-H --max-buffer-tim", "--max-buffer-tim", "--max-buffer-time", "--hidden [pattern] [path]...")]
    [DataRow("--unres", "--unres", "--unrestricted", "--unrestricted [pattern] [path]...")]
    [DataRow("-I --nope", "--nope", "--ignore", "[OPTIONS] [pattern] [path]...")]
    [DataRow("-HIuu --nope", "--nope", "--ignore", "--hidden --unrestricted [pattern] [path]...")]
    public void Parse_UnknownArgumentAfterThem_CountsTheSuggestedOptionAsGiven(string commandLine, string shown, string similar, string usage)
    {
        FdParseResult result = Parse(commandLine.Split(' '));

        Assert.AreEqual(
            $"error: unexpected argument '{shown}' found\n\n  tip: a similar argument exists: '{similar}'\n\nUsage: fd {usage}" + Footer,
            result.ErrorText);
    }
}
