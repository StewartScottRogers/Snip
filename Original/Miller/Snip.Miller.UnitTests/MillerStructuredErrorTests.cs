using Snip.UserSettings;

namespace Snip.Miller;

/// <summary>Command-line errors as JSON (<c>--errors-json</c>, <c>MLR_ERRORS_JSON</c>), each text as measured from mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerStructuredErrorTests
{
    private const string MainHint = "  \"hint\": \"Run 'mlr --help' for a list of main flags.\"";

    [TestMethod]
    [DataRow("nothing", "--x", "-x")]
    [DataRow("bar", "--f", "-f")]
    [DataRow("bootstrap", "--n", "-n")]
    [DataRow("bootstrap-ci", "--a", "-a")]
    [DataRow("case", "--k", "-k")]
    [DataRow("cat", "--n", "-N -n")]
    [DataRow("clean-whitespace", "--k", "-k")]
    [DataRow("count-distinct", "--f", "-f")]
    [DataRow("count", "--g", "-g")]
    [DataRow("count-similar", "--g", "-g")]
    [DataRow("cut", "--f", "-f")]
    [DataRow("decimate", "--b", "-b")]
    [DataRow("describe", "--n", "-n")]
    [DataRow("fill-down", "---all", "--all")]
    [DataRow("fill-empty", "--v", "-v")]
    [DataRow("filter", "--f", "")]
    [DataRow("flatten", "--f", "-f")]
    [DataRow("format-values", "--i", "-i")]
    [DataRow("fraction", "--f", "-f")]
    [DataRow("gap", "--g", "-g")]
    [DataRow("grep", "--i", "-i")]
    [DataRow("gsub", "--f", "")]
    [DataRow("having-fields", "---at-least", "--at-least")]
    [DataRow("head", "--g", "-g")]
    [DataRow("histogram", "--f", "-f")]
    [DataRow("json-parse", "--f", "-f")]
    [DataRow("json-stringify", "--f", "-f")]
    [DataRow("join", "--f", "")]
    [DataRow("least-frequent", "--f", "-f")]
    [DataRow("merge-fields", "--a", "-a")]
    [DataRow("most-frequent", "--f", "-f")]
    [DataRow("nest", "---explode", "--explode --implode")]
    [DataRow("put", "--f", "")]
    [DataRow("rank", "--f", "-f")]
    [DataRow("rename", "--r", "-r")]
    [DataRow("reorder", "--e", "-e")]
    [DataRow("repeat", "--n", "-n")]
    [DataRow("reshape", "--i", "-i")]
    [DataRow("sample", "--g", "-g")]
    [DataRow("sec2gmt", "--1", "-1")]
    [DataRow("seqgen", "--f", "-f")]
    [DataRow("sort", "--f", "-f -nf")]
    [DataRow("sort-within-records", "--f", "-f")]
    [DataRow("sparkline", "--f", "-f")]
    [DataRow("sparsify", "--s", "-s")]
    [DataRow("split", "--n", "")]
    [DataRow("ssub", "--f", "")]
    [DataRow("stats1", "--a", "-a")]
    [DataRow("stats2", "--a", "-a")]
    [DataRow("step", "--a", "-a")]
    [DataRow("sub", "--f", "")]
    [DataRow("summary", "--a", "-a")]
    [DataRow("surv", "--d", "--md")]
    [DataRow("tail", "--g", "-g")]
    [DataRow("tee", "--a", "-a")]
    [DataRow("template", "--f", "-f")]
    [DataRow("top", "--f", "-F -f")]
    [DataRow("unflatten", "--f", "-f")]
    [DataRow("uniq", "--g", "-g")]
    [DataRow("unspace", "--f", "-f")]
    [DataRow("unsparsify", "---fill-with", "--fill-with")]
    public void Run_WrongOptionOfAVerb_NamesTheNearMatchesMlrNames(string verb, string option, string matches)
    {
        (_, _, string error) = FakeMillerSystem.Run("--errors-json", "-n", verb, option);

        Assert.AreEqual(matches, NearMatches(error), error);
    }

    [TestMethod]
    public void Run_UnknownFlag_WritesTheObject()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--errors-json", "--icvs", "cat", "in.csv");

        Assert.AreEqual(
            (1, string.Empty, "{\n  \"error\": \"mlr: option \\\"--icvs\\\" not recognized. Please run \\\"mlr --help\\\" for usage information.\",\n"
                + "  \"kind\": \"unknown-flag\",\n  \"token\": \"--icvs\",\n" + MainHint + ",\n"
                + "  \"did_you_mean\": [\n    \"--icsv\",\n    \"--ifs\",\n    \"--ips\"\n  ]\n}\n"),
            (exitCode, output, error));
    }

    [TestMethod]
    public void Run_UnknownFlagWithCharactersToEscape_EscapesThemAsGoDoes()
    {
        (_, _, string error) = FakeMillerSystem.Run("--errors-json", "--<&>é\b\f\n\r\t\u0001\u2028\u2029\"\\", "cat");

        StringAssert.Contains(error, "\"token\": \"--\\u003c\\u0026\\u003eé\\b\\f\\n\\r\\t\\u0001\\u2028\\u2029\\\"\\\\\",\n");
    }

    [TestMethod]
    public void Run_VeryLongUnknownFlag_HasNoNearMatch()
    {
        (_, _, string error) = FakeMillerSystem.Run("--errors-json", "--" + new string('x', 100_000), "cat");

        Assert.AreEqual(string.Empty, NearMatches(error));
    }

    [TestMethod]
    public void Run_UnknownVerb_NamesNearVerbs()
    {
        (_, _, string error) = FakeMillerSystem.Run("--errors-json", "-n", "hed");

        StringAssert.Contains(error, "\"kind\": \"unknown-verb\",\n  \"token\": \"hed\",\n  \"hint\": \"Run 'mlr -l' for a list of verbs, or 'mlr help verb \\u003cname\\u003e' for details.\"");
        StringAssert.Contains(NearMatches(error), "head");
    }

    [TestMethod]
    public void Run_UnknownVerbFlag_WritesTheUsageBeforeTheObject()
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run("--errors-json", "-n", "head", "-x", "3");

        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(error, "Usage: mlr head [options]\n");
        StringAssert.EndsWith(
            error,
            "-h|--help  Show this message.\n{\n  \"error\": \"mlr head: option \\\"-x\\\" not recognized\",\n  \"kind\": \"verb-option-error\",\n"
                + "  \"token\": \"-x\",\n  \"verb\": \"head\",\n  \"hint\": \"Run 'mlr head --help' for a list of options.\",\n"
                + "  \"did_you_mean\": [\n    \"-g\",\n    \"-n\"\n  ]\n}\n");
    }

    [TestMethod]
    public void Run_DslParseError_KeepsTheFirstLineAsText()
    {
        (_, _, string error) = FakeMillerSystem.Run("--errors-json", "-n", "put", "$x=");

        Assert.AreEqual(
            "mlr: cannot parse DSL expression.\n{\n  \"error\": \"parse error: unexpected EOF (\\\"\\\")\",\n  \"kind\": \"dsl-parse-error\",\n"
                + "  \"hint\": \"Run 'mlr put --help' for DSL syntax reference.\"\n}\n",
            error);
    }

    [TestMethod]
    public void Run_DslFileThatIsNotThere_IsADslParseError()
    {
        (_, _, string error) = FakeMillerSystem.Run("--errors-json", "-n", "put", "-f", "nosuch.mlr");

        StringAssert.Contains(error, "\"kind\": \"dsl-parse-error\"");
    }

    [TestMethod]
    [DataRow("function strlen invoked with 2 arguments; expected 1", "-n", "put", "strlen(1,2)")]
    [DataRow("TZ environment variable appears malformed: \\\"nosuch\\\"", "-n", "--tz", "nosuch", "cat")]
    [DataRow("mlr stats1: accumulator \\\"nosuch\\\" not found", "-n", "stats1", "-a", "nosuch", "-f", "x")]
    [DataRow("mlr step: -a and -f are both required arguments", "-n", "step")]
    [DataRow("unrecognized input format \\\"nosuch\\\"", "-n", "-i", "nosuch", "cat")]
    [DataRow("mlr: 'then' must have a verb after it.", "-n", "cat", "then")]
    [DataRow("mlr: --profile \\\"x\\\" was specified along with --norc, which disables .mlrrc processing.", "-n", "--norc", "--profile", "x", "cat")]
    public void Run_OtherError_IsGenericAndNamesMlrOnlyWhereMlrsErrorDoes(string message, params string[] arguments)
    {
        (_, _, string error) = FakeMillerSystem.Run(["--errors-json", .. arguments]);

        Assert.AreEqual("{\n  \"error\": \"" + message + "\",\n  \"kind\": \"generic\"\n}\n", error);
    }

    [TestMethod]
    public void Run_UnusableFloatFormat_KeepsTheLineOnStandardOutput()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--errors-json", "-n", "--ofmt", "%s%s", "cat");

        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(output, "mlr: unhandled format string ");
        StringAssert.StartsWith(error, "{\n  \"error\": \"unhandled format string ");
    }

    [TestMethod]
    [DataRow("-n", "put", "begin{@x=nosuchf(1)}", DisplayName = "unknown function")]
    [DataRow("-n", "join", "-f", "nosuch.csv", "-j", "a", DisplayName = "missing left file")]
    [DataRow("cat", "nosuch.csv", DisplayName = "missing input file")]
    [DataRow("-n", "-o", "nosuch", "cat", DisplayName = "unknown output format")]
    public void Run_ErrorMlrOnlyPrints_StaysText(params string[] arguments)
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run(["--errors-json", .. arguments]);

        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(error, "mlr: ");
    }

    [TestMethod]
    [DataRow("-n", "nosuch", "--errors-json", DisplayName = "after the error")]
    [DataRow("-n", "nosuch", "then", "cat", "--errors-json", DisplayName = "after the chain")]
    public void Run_FlagAnywhere_CountsForTheError(params string[] arguments) =>
        StringAssert.StartsWith(FakeMillerSystem.Run(arguments).Error, "{\n");

    [TestMethod]
    [DataRow("1", "{")]
    [DataRow("true", "{")]
    [DataRow("YES", "{")]
    [DataRow("on", "mlr: ")]
    [DataRow("0", "mlr: ")]
    public void Run_Variable_AsksForJsonOnlyWithTheValuesMlrKnows(string value, string start)
    {
        FakeMillerSystem system = new();
        system.Variables["MLR_ERRORS_JSON"] = value;

        StringAssert.StartsWith(FakeMillerSystem.RunWith(system, string.Empty, "-n", "nosuch").Error, start);
    }

    [TestMethod]
    public void Run_VariableWhileSettingsAreIgnored_WritesText()
    {
        FakeMillerSystem system = new();
        system.Variables["MLR_ERRORS_JSON"] = "1";
        using IDisposable ignoring = UserSettingsGate.StartIgnoring();

        StringAssert.StartsWith(FakeMillerSystem.RunWith(system, string.Empty, "-n", "nosuch").Error, "mlr: ");
    }

    /// <summary>Gives the names in the object's <c>did_you_mean</c>, separated by spaces.</summary>
    private static string NearMatches(string error)
    {
        const string start = "\"did_you_mean\": [";
        int from = error.IndexOf(start, StringComparison.Ordinal);
        if (from < 0)
        {
            return string.Empty;
        }

        string list = error[(from + start.Length)..error.IndexOf("\n  ]", from, StringComparison.Ordinal)];
        return string.Join(' ', list.Split(',').Select(name => name.Trim().Trim('"')));
    }
}
