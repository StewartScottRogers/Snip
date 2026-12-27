namespace Snip.Fd.Options;

/// <summary>Parsing of <c>-l</c> and <c>--hyperlink</c>. Each answer was measured on fd 10.5.2.</summary>
[TestClass]
public sealed class ListDetailsAndHyperlinkParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    [TestMethod]
    [DataRow("-l")]
    [DataRow("--list-details")]
    [DataRow("-l -l --batch-size 2")]
    public void Parse_ListDetails_IsKept(string commandLine) => Assert.IsTrue(ParseOk(commandLine).ListDetails);

    [TestMethod]
    [DataRow("a", FdWhen.Never)]
    [DataRow("--hyperlink", FdWhen.Auto)]
    [DataRow("--hyper", FdWhen.Auto)]
    [DataRow("--hyperlink=auto", FdWhen.Auto)]
    [DataRow("--hyperlink=always", FdWhen.Always)]
    [DataRow("--hyper=never", FdWhen.Never)]
    [DataRow("--hyperlink=always --hyperlink=never", FdWhen.Never)]
    public void Parse_Hyperlink_TheLastOneGivenWins(string commandLine, FdWhen when) => Assert.AreEqual(when, ParseOk(commandLine).Hyperlink);

    [TestMethod]
    public void Parse_HyperlinkWithItsValueApart_TakesTheNextArgumentAsThePattern() => Assert.AreEqual("never", ParseOk("--hyperlink never").Pattern);

    [TestMethod]
    [DataRow("-l -a", "'--list-details' cannot be used with '--absolute-path'", "--list-details [pattern] [path]...")]
    [DataRow("-a -l", "'--absolute-path' cannot be used with '--list-details'", "--absolute-path [pattern] [path]...")]
    [DataRow("-l -0", "'--list-details' cannot be used with '--print0'", "--list-details [pattern] [path]...")]
    [DataRow("-l --format x", "'--list-details' cannot be used with '--format <fmt>'", "--list-details [pattern] [path]...")]
    [DataRow("-l -x echo", "'--list-details' cannot be used with '--exec <cmd>...'", "--list-details [pattern] [path]...")]
    [DataRow("-X echo ; -l", "'--exec-batch <cmd>...' cannot be used with '--list-details'", "--exec-batch <cmd>... [pattern] [path]...")]
    [DataRow("-l -1", "'--list-details' cannot be used with '-1'", "--list-details [pattern] [path]...")]
    [DataRow("-q -l", "'--quiet' cannot be used with:\n  --list-details\n  --exec <cmd>...\n  --exec-batch <cmd>...", "--quiet [pattern] [path]...")]
    [DataRow("-l -a -q -0", "'--list-details' cannot be used with:\n  --absolute-path\n  --quiet\n  --print0", "--list-details [pattern] [path]...")]
    public void Parse_ListDetailsBesideWhatFdRefuses_GivesClapsConflict(string commandLine, string conflict, string usage) =>
        AssertError($"error: the argument {conflict}\n\nUsage: fd {usage}{Footer}", commandLine);

    [TestMethod]
    [DataRow("--hyperlink=", "a value is required for '--hyperlink[=<when>]' but none was supplied\n  [possible values: auto, always, never]")]
    [DataRow("--hyper=bogus", "invalid value 'bogus' for '--hyperlink[=<when>]'\n  [possible values: auto, always, never]")]
    [DataRow("--list-details=1", "unexpected value '1' for '--list-details' found; no more were expected\n\nUsage: fd --list-details [pattern] [path]...")]
    public void Parse_AValueFdRefuses_IsRefused(string commandLine, string error) => AssertError($"error: {error}{Footer}", commandLine);

    [TestMethod]
    public void Parse_EveryShortNameFdKnows_IsPorted() =>
        Assert.IsTrue(FdOptionCatalogue.UpstreamShortNames.All(name => FdOptionCatalogue.FindShort(name, unix: true) is not null));

    private static FdOptions ParseOk(string commandLine)
    {
        FdParseResult result = FdCommandLineParser.Parse(commandLine.Split(' '), "fd", unix: true);
        Assert.AreEqual(string.Empty, result.ErrorText);
        return result.Options!;
    }

    private static void AssertError(string expected, string commandLine) =>
        Assert.AreEqual(expected, FdCommandLineParser.Parse(commandLine.Split(' '), "fd", unix: true).ErrorText);
}
