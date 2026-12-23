using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

/// <summary>What each verb says to a wrong command line, measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class RecordVerbFlagsTests
{
    [TestMethod]
    [DataRow("tac")]
    [DataRow("group-by")]
    [DataRow("group-like")]
    [DataRow("decimate")]
    [DataRow("gap")]
    [DataRow("grep")]
    [DataRow("repeat")]
    [DataRow("skip-trivial-records")]
    [DataRow("check")]
    public void Parse_UnknownFlag_IsRefused(string verb)
    {
        VerbParseResult result = Parse(verb, "-q");

        Assert.AreEqual((1, $"mlr {verb}: option \"-q\" not recognized\n"), (result.ExitCode, result.StandardError));
    }

    [TestMethod]
    [DataRow("group-by", new string[0], "mlr group-by: group-by field names required\n")]
    [DataRow("grep", new[] { "-i", "-v" }, "mlr grep: pattern required\n")]
    [DataRow("repeat", new string[0], "mlr repeat: -n or -f is required\n")]
    [DataRow("repeat", new[] { "-f" }, "mlr repeat: option \"-f\" missing argument(s)\n")]
    [DataRow("repeat", new[] { "-n", "x" }, "mlr repeat: could not scan flag \"x\" argument \"x\" as int\n")]
    [DataRow("decimate", new[] { "-g" }, "mlr decimate: option \"-g\" missing argument(s)\n")]
    [DataRow("decimate", new[] { "-n", "x" }, "mlr decimate: could not scan flag \"x\" argument \"x\" as int\n")]
    [DataRow("decimate", new[] { "-n", "0" }, "mlr decimate: -n must be positive\n")]
    [DataRow("decimate", new[] { "-n", "-3" }, "mlr decimate: -n must be positive\n")]
    [DataRow("gap", new[] { "-g" }, "mlr gap: option \"-g\" missing argument(s)\n")]
    public void Parse_MissingOrWrongValue_IsRefused(string verb, string[] flags, string expected)
    {
        VerbParseResult result = Parse(verb, flags);

        Assert.AreEqual((1, expected), (result.ExitCode, result.StandardError));
    }

    [TestMethod]
    [DataRow(new string[0], DisplayName = "no flag")]
    [DataRow(new[] { "-n", "-1" }, DisplayName = "-1, mlr's mark for no -n")]
    public void Parse_GapWithoutCountOrFields_PrintsTheUsageAsAnError(string[] flags)
    {
        VerbParseResult result = Parse("gap", flags);

        Assert.AreEqual((1, string.Empty, GapVerb.Entry.Usage), (result.ExitCode, result.StandardOutput, result.StandardError));
    }

    private static VerbParseResult Parse(string verb, params string[] flags) =>
        new VerbTestRun(RecordsVerbCatalogue.Verbs.Single(entry => entry.Name == verb)).Parse(flags);
}
