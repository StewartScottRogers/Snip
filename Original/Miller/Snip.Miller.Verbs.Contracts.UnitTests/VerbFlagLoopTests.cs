namespace Snip.Miller.Verbs.Contracts;

[TestClass]
public sealed class VerbFlagLoopTests
{
    private const string Usage = "Usage: mlr sample [options]\n";

    private static readonly Dictionary<string, VerbFlagHandler<List<string>>> Flags = new(StringComparer.Ordinal)
    {
        ["-a"] = (settings, flag, _) => Add(settings, flag),
        ["-f"] = (settings, flag, cursor) => cursor.TakeText(flag, settings.Add),
    };

    [TestMethod]
    [DataRow(new[] { "sample", "-a", "-f", "x", "then", "cat" }, 4, DisplayName = "a word ends the flags")]
    [DataRow(new[] { "sample", "-a", "-f", "x", "--", "-n" }, 4, DisplayName = "a double dash ends the flags")]
    [DataRow(new[] { "sample", "-a", "-f", "x" }, 4, DisplayName = "the end of the line ends the flags")]
    public void Run_KnownFlags_AreReadUpToTheEndOfTheFlags(string[] arguments, int expectedIndex)
    {
        VerbArgumentCursor cursor = new("sample", arguments, 0);
        List<string> settings = [];

        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Flags, Usage);

        Assert.IsNull(stop);
        Assert.AreEqual(expectedIndex, cursor.Index);
        Assert.AreSequenceEqual(new[] { "-a", "x" }, settings);
    }

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void Run_HelpFlag_GivesTheUsage(string flag)
    {
        VerbParseResult? stop = VerbFlagLoop.Run(new("sample", ["sample", flag, "-q"], 0), [], Flags, Usage);

        Assert.AreEqual((VerbParseOutcome.HelpRequested, Usage, string.Empty, 0), (stop!.Outcome, stop.StandardOutput, stop.StandardError, stop.ExitCode));
    }

    [TestMethod]
    [DataRow(false, "mlr sample: option \"-q\" not recognized\n")]
    [DataRow(true, Usage + "mlr sample: option \"-q\" not recognized\n")]
    public void Run_UnknownFlag_IsRefused(bool writesUsage, string expected)
    {
        VerbParseResult? stop = VerbFlagLoop.Run(new("sample", ["sample", "-q"], 0), [], Flags, Usage, writesUsage);

        Assert.AreEqual((VerbParseOutcome.Failed, string.Empty, expected, 1), (stop!.Outcome, stop.StandardOutput, stop.StandardError, stop.ExitCode));
    }

    [TestMethod]
    public void Run_UnknownFlagWithItsOwnText_WritesOnlyThatText()
    {
        VerbParseResult? stop = VerbFlagLoop.Run(new("sample", ["sample", "-q"], 0), [], Flags, Usage, notRecognizedText: "own text");

        Assert.AreEqual((VerbParseOutcome.Failed, "own text\n", 1), (stop!.Outcome, stop.StandardError, stop.ExitCode));
    }

    private static VerbParseResult? Add(List<string> settings, string flag)
    {
        settings.Add(flag);
        return null;
    }
}
