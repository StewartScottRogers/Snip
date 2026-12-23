using System.Security.Cryptography;
using System.Text;
using Snip.Miller.Help;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

[TestClass]
public sealed class MillerHelpTests
{
    private const string VerbSeparator = "================================================================\n";

    [TestMethod]
    [DataRow(new[] { "-g" }, "mlr -g", DisplayName = "-g")]
    [DataRow(new[] { "help", "flags" }, "mlr help flags", DisplayName = "help flags")]
    [DataRow(new[] { "help", "flag", "--icsv" }, "mlr help flag --icsv", DisplayName = "help flag")]
    [DataRow(new[] { "help", "output-colorization" }, "mlr help output-colorization", DisplayName = "topic about colours snip does not write")]
    [DataRow(new[] { "help", "sec2gmt" }, "mlr help sec2gmt", DisplayName = "search for a name")]
    [DataRow(new[] { "help", "function", "abs", "--as-json" }, "mlr help function abs --as-json", DisplayName = "--as-json")]
    [DataRow(new[] { "regtest" }, "mlr regtest", DisplayName = "other terminal")]
    public void NotYetPorted_UnportedHelp_AnswersExitTwo(string[] arguments, string what)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, $"snip data: {what} is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "tail", "in.csv" }, DisplayName = "first verb")]
    [DataRow(new[] { "--icsv", "cat", "then", "tail", "in.csv" }, DisplayName = "after then")]
    public void NotYetPorted_VerbLeftOutOfThePortedVerbs_AnswersExitTwo(string[] arguments)
    {
        FakeMillerSystem system = new();
        system.PortedVerbs.Remove("tail");

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((2, string.Empty, "snip data: verb tail is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Terminal_HelpVerbNamingAnUnportedVerb_PrintsTheEarlierUsagesThenAnswersExitTwo()
    {
        FakeMillerSystem system = new();
        system.PortedVerbs.Remove("tail");

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "help", "verb", "head", "tail", "cat");

        Assert.AreEqual(2, exitCode);
        StringAssert.StartsWith(output, "head\nUsage: mlr head [options]\n");
        Assert.EndsWith("-h|--help  Show this message.\n", output);
        Assert.AreEqual("snip data: verb tail is not yet ported from Miller.\n", error);
    }

    [TestMethod]
    [DataRow("stats1")]
    [DataRow("reshape")]
    [DataRow("join")]
    [DataRow("put")]
    [DataRow("nothing")]
    [DataRow("seqgen")]
    public void Terminal_HelpVerb_PrintsEachFamilysUsage(string verb)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("help", "verb", verb);

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, $"{verb}\nUsage: mlr {verb} ");
    }

    [TestMethod]
    [DataRow("-l", "list-verbs", "4a563662b2174a7ac1630d19e3d3e065575d20bccec72d934093e6d5d246e8e1")]
    [DataRow("-f", "list-functions", "76934bb7159032599110cbb3b60ddfefd6bfdae381842a4eb245e866dd9fc0d6")]
    [DataRow("-F", "usage-functions", "6bcf3583cd063f4c9c649f40100bc770a719abd3e15f2542883ff5b027ed1aa1")]
    [DataRow("-k", "list-keywords", "8cc946e7427ddd4b1cda9317aaad328c5f9ad099e8176ce9539f35fdfe7d9d51")]
    [DataRow("-K", "usage-keywords", "bee1de959c4e51b63c5628023f9847788055bb686caf5b5db00e5d1e047a9c42")]
    public void Information_Shorthand_WritesMlrsBytesAsItsTopicDoes(string flag, string topic, string sha256)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(flag);

        Assert.AreEqual((0, sha256, string.Empty), (exitCode, Sha256(output), error));
        Assert.AreEqual((0, output, string.Empty), FakeMillerSystem.Run("help", topic));
    }

    [TestMethod]
    [DataRow(new[] { "--list-color-codes" }, "3ff91e947fc325fc75a770627fec8042e236fa3520994d1493d020cf7a034051", DisplayName = "--list-color-codes")]
    [DataRow(new[] { "--list-color-names" }, "a129a3309dde0b6040f70475b3bbcc38c4dfdbe9699a14592cc782ade0ca4fcd", DisplayName = "--list-color-names")]
    [DataRow(new[] { "help", "topics" }, "2ec2b1ec13b62886c9db42db9c56ea067c6a28dc30a391c40dac3c458f1c5f37", DisplayName = "help topics")]
    [DataRow(new[] { "help", "usage-functions-by-class" }, "d4c2bcf1e7e6323fddfd3006a18add76e0a6bd893c92d96e6ba83f93f6828d68", DisplayName = "help usage-functions-by-class")]
    public void Help_FixedText_WritesMlrsBytes(string[] arguments, string sha256)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((0, sha256, string.Empty), (exitCode, Sha256(output), error));
    }

    [TestMethod]
    [DataRow(new[] { "help", "topics", "extra" }, "mlr help topics takes no additional argument.\n", "", DisplayName = "fixed topic and a word")]
    [DataRow(new[] { "help", "list-verbs", "x" }, "mlr help list-verbs takes no additional argument.\n", "", DisplayName = "list-verbs and a word")]
    [DataRow(new[] { "help", "usage-verbs", "x" }, "mlr help usage-verbs takes no additional argument.\n", "", DisplayName = "usage-verbs and a word")]
    [DataRow(new[] { "help", "list-function-classes" }, "arithmetic\nboolean\ncollections\nconversion\nhashing\nhigher-order-functions\nmath\nstats\nstring\nsystem\ntime\ntyping\n", "", DisplayName = "list-function-classes")]
    [DataRow(new[] { "help", "function" }, "mlr help function takes at least one required argument.\n", "", DisplayName = "function without a name")]
    [DataRow(new[] { "help", "keyword" }, "mlr help keyword takes at least one required argument.\n", "", DisplayName = "keyword without a name")]
    [DataRow(new[] { "help", "list-functions-in-class" }, "mlr help list-functions-in-class takes at least one required argument.\n", "", DisplayName = "class without a name")]
    [DataRow(new[] { "help", "function", "abs", "nosuch", "pow" }, "abs  (class=math #args=1) Absolute value.\npow  (class=arithmetic #args=2) Exponentiation. Same as **, but as a function.\n", "Function \"nosuch\" not found.\n", DisplayName = "functions, one unknown")]
    [DataRow(new[] { "help", "keyword", "all", "nosuch" }, "all: used in \"emit1\", \"emit\", \"emitp\", and \"unset\" as a synonym for @*\nmlr: unrecognized keyword \"nosuch\".\n", "", DisplayName = "keywords, one unknown")]
    [DataRow(new[] { "help", "list-functions-in-class", "hashing", "nosuch", "hashing" }, "md5\nsha1\nsha256\nsha512\nmd5\nsha1\nsha256\nsha512\n", "", DisplayName = "classes, one unknown")]
    public void Terminal_HelpTopicAndNames_MatchesMeasuredMlr(string[] arguments, string expectedOutput, string expectedError) =>
        Assert.AreEqual((0, expectedOutput, expectedError), FakeMillerSystem.Run(arguments));

    [TestMethod]
    public void Information_UsageOfEveryVerb_WritesEachAfterASeparatorAndOneAtTheEnd()
    {
        FakeMillerSystem system = new();
        foreach (string name in MillerVerbCatalogue.MillerVerbNames)
        {
            system.PortedVerbs.TryAdd(name, new NothingVerb());
        }

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "-L");

        string expected = string.Join('\n', MillerVerbCatalogue.MillerVerbNames.Select(name => $"{VerbSeparator}{name}\n{system.PortedVerbs[name].Usage}")) + VerbSeparator;
        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Information_UsageOfEveryVerbWithOneUnported_WritesTheEarlierUsagesThenAnswersExitTwo()
    {
        FakeMillerSystem system = new();
        system.PortedVerbs.TryAdd("bar", new NothingVerb());
        system.PortedVerbs.Remove("bootstrap");

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "-L");

        string expected = $"{VerbSeparator}altkv\n{system.PortedVerbs["altkv"].Usage}\n{VerbSeparator}bar\n{system.PortedVerbs["bar"].Usage}";
        Assert.AreEqual((2, expected, "snip data: verb bootstrap is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("dkvpx", 2, "snip data: the dkvpx format is not yet ported from Miller.\n")]
    [DataRow("recutils", 0, "")]
    public void Answer_FileFormats_StopsAtTheFirstUnportedFormat(string unportedFormat, int expectedExitCode, string expectedError)
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new MillerHelpTopics(MillerVerbCatalogue.Ported, [unportedFormat], output, error).Answer("file-formats", []);

        string expected = string.Concat(MillerTopicHelp.FileFormats.TakeWhile(format => format.Key != unportedFormat).Select(format => format.Value));
        Assert.AreEqual((expectedExitCode, expected, expectedError), (exitCode, output.ToString(), error.ToString()));
    }

    private static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
