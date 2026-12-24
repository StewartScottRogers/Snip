using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Miller.Help;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>Pins <c>help {name}</c> and <c>help find {text}</c> against what the pinned mlr 6.24.0 writes, and where they stop at an unported part.</summary>
[TestClass]
public sealed class MillerHelpSearchTests
{
    private const string NotFoundNoSuch = "No help found for \"nosuch\". Please try 'mlr help find nosuch' for approximate match.\nSee also 'mlr help topics'.\n";
    private const string Strlen = "strlen  (class=string #args=1) String length in UTF-8 characters, or bytes-value length in bytes.\n";
    private const string Env = "ENV: access to environment variables by name, e.g. '$home = ENV[\"HOME\"]'\n";

    [TestMethod]
    [DataRow(new[] { "nosuch" }, NotFoundNoSuch, DisplayName = "unknown")]
    [DataRow(new[] { "strlen", "nosuch", "ENV", "strlen" }, Strlen + NotFoundNoSuch + Env + Strlen, DisplayName = "several words, one unknown, one twice")]
    [DataRow(new[] { "--icsv", "-c" }, "--icsv\nUse CSV format for input data.\n-c\nUse CSV format for input and output data.\n", DisplayName = "flag and alias")]
    [DataRow(new[] { "" }, "No help found for \"\". Please try 'mlr help find ' for approximate match.\nSee also 'mlr help topics'.\n", DisplayName = "empty")]
    [DataRow(new[] { "STRLEN" }, "No help found for \"STRLEN\". Please try 'mlr help find STRLEN' for approximate match.\nSee also 'mlr help topics'.\n", DisplayName = "capitals")]
    [DataRow(new[] { "strlen", "find" }, Strlen + "No help found for \"find\". Please try 'mlr help find find' for approximate match.\nSee also 'mlr help topics'.\n", DisplayName = "find as a later word")]
    [DataRow(new[] { "find", "strle", "ENV", "nosuch" }, Strlen + Env + "No help found for \"nosuch\". See also 'mlr help topics'.\n", DisplayName = "find")]
    [DataRow(new[] { "find", "icsv" }, "--icsv\nUse CSV format for input data.\n--icsvlite\nUse CSV-lite format for input data.\nNo help found for \"icsv\". See also 'mlr help topics'.\n", DisplayName = "find flags only")]
    [DataRow(new[] { "find", "epoch" }, "No help found for \"epoch\". See also 'mlr help topics'.\n", DisplayName = "find a word of a description")]
    public void Terminal_HelpSearch_MatchesMeasuredMlr(string[] words, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), FakeMillerSystem.Run(["help", .. words]));

    [TestMethod]
    public void Terminal_HelpNameOfAVerbAndAFunction_PrintsBothAsMlrDoes()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("help", "sec2gmt");

        string sha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(output)));
        Assert.AreEqual((0, "b3399f819f267333c98d648f6693a38f286e8a261d0c254f741198cebde233f2", string.Empty), (exitCode, sha256, error), output);
    }

    [TestMethod]
    public void Terminal_HelpFindWithoutAWord_AnswersExitOneOnStandardOutput() =>
        Assert.AreEqual((1, "mlr help find: need one or more things to search for.\n", string.Empty), FakeMillerSystem.Run("help", "find"));

    [TestMethod]
    [DataRow("--zstdin", "main flag --zstdin", "help", "strlen", "--zstdin", "ENV", DisplayName = "name of an unported flag")]
    [DataRow("--zstdin", "main flag --zstdin", "help", "find", "strle", "zstdin", "ENV", DisplayName = "part of the name of an unported flag")]
    [DataRow("tail", "verb tail", "help", "strlen", "tail", "ENV", DisplayName = "name of an unported verb")]
    [DataRow("tail", "verb tail", "help", "find", "strle", "tail", "ENV", DisplayName = "part of the name of an unported verb")]
    public void Terminal_SearchThatReachesAnUnportedPart_PrintsWhatComesBeforeThenAnswersExitTwo(string unported, string what, params string[] arguments)
    {
        FakeMillerSystem system = new();
        system.PortedVerbs.Remove(unported);

        Assert.AreEqual((2, Strlen, $"snip data: {what} is not yet ported from Miller.\n"), FakeMillerSystem.RunWith(system, string.Empty, arguments));
    }

    [TestMethod]
    public void ForPartsOfNames_UnportedFlagAmongThoseFound_PrintsTheEarlierOnesThenAnswersExitTwo() =>
        Assert.AreEqual(
            (2, "--icsv\nUse CSV format for input data.\n", "snip data: main flag --icsvlite is not yet ported from Miller.\n"),
            Search(search => search.ForPartsOfNames(["icsv", "strlen"]), flag => flag == "--icsvlite", name => name));

    [TestMethod]
    public void ForNames_Heading_IsPutRoundTheNameOnly() =>
        Assert.AreEqual(
            (0, "<--icsv>\nUse CSV format for input data.\n<strlen>" + Strlen[6..] + "<ENV>" + Env[3..], string.Empty),
            Search(search => search.ForNames(["--icsv", "strlen", "ENV"]), _ => false, name => $"<{name}>"));

    [TestMethod]
    public void NotYetPortedTopics_AreAnsweredByNothingElse()
    {
        foreach (string topic in MillerHelpTopics.NotYetPortedTopics)
        {
            Assert.AreEqual((2, string.Empty, $"snip data: mlr help {topic} is not yet ported from Miller.\n"), FakeMillerSystem.Run("help", topic));
        }
    }

    [TestMethod]
    public void NotYetPortedTopics_HoldEveryListedTopicThatIsNotAnswered()
    {
        string[] topics = [.. Regex.Matches(MillerTopicHelp.Text("topics")!, "(?m)^  mlr help (.+)$").Select(match => match.Groups[1].Value)];

        Assert.Contains("auxents", topics);
        foreach (string topic in topics)
        {
            Assert.DoesNotContain("No help found", FakeMillerSystem.Run("help", topic).Output, topic);
        }
    }

    private static (int ExitCode, string Output, string Error) Search(Func<MillerHelpSearch, int> search, Func<string, bool> isUnportedFlag, Func<string, string> heading)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = search(new MillerHelpSearch(MillerVerbCatalogue.Ported, isUnportedFlag, heading, output, error));
        return (exitCode, output.ToString(), error.ToString());
    }
}
