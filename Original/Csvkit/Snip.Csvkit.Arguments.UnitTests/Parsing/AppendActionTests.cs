using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>
/// Pins argparse's <c>append</c> action of CPython 3.14.11 (<c>_AppendAction</c>, Lib/argparse.py lines 1065-1101,
/// and <c>_copy_items</c>, lines 140-149), as csvsql's <c>--query</c>, <c>--prefix</c> and <c>--engine-option</c> use it.
/// </summary>
[TestClass]
public sealed class AppendActionTests
{
    private static readonly List<object?> PrefixDefault = [];

    private static ArgumentParser CreateParser()
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { OptionStrings = ["--query"], Dest = "queries", Action = ArgumentAction.Append });
        parser.AddArgument(new Argument { OptionStrings = ["--prefix"], Action = ArgumentAction.Append, Default = PrefixDefault });
        parser.AddArgument(new Argument { OptionStrings = ["--engine-option"], Dest = "engine_option", Nargs = ArgumentNargs.Exactly(2), Action = ArgumentAction.Append, Default = new List<object?>() });
        return parser;
    }

    [TestMethod]
    public void Parse_NotGiven_KeepsTheDefaults()
    {
        ArgumentValues values = CreateParser().Parse([], CsvcutParser.Console()).Values!;

        Assert.IsNull(values["queries"]);
        Assert.AreSame(PrefixDefault, values["prefix"]);
    }

    [TestMethod]
    public void Parse_GivenTwice_AppendsEachValueInOrder()
    {
        ArgumentValues values = CreateParser().Parse(["--query", "a", "--query=b"], CsvcutParser.Console()).Values!;

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, (List<object?>)values["queries"]!);
    }

    [TestMethod]
    public void Parse_ListDefault_IsCopiedNotChanged()
    {
        ArgumentValues values = CreateParser().Parse(["--prefix", "OR IGNORE"], CsvcutParser.Console()).Values!;

        CollectionAssert.AreEqual(new object?[] { "OR IGNORE" }, (List<object?>)values["prefix"]!);
        Assert.IsEmpty(PrefixDefault);
    }

    [TestMethod]
    public void Parse_NargsTwo_AppendsEachPairAsAList()
    {
        ArgumentValues values = CreateParser().Parse(["--engine-option", "a", "1", "--engine-option", "b", "2"], CsvcutParser.Console()).Values!;

        List<object?> pairs = (List<object?>)values["engine_option"]!;
        Assert.HasCount(2, pairs);
        CollectionAssert.AreEqual(new object?[] { "a", "1" }, (List<object?>)pairs[0]!);
        CollectionAssert.AreEqual(new object?[] { "b", "2" }, (List<object?>)pairs[1]!);
    }

    [TestMethod]
    public void Parse_NargsTwoGivenOne_ReportsExpected2Arguments()
    {
        ArgumentParseOutcome outcome = CreateParser().Parse(["--engine-option", "a"], CsvcutParser.Console());

        Assert.AreEqual(2, outcome.ExitCode);
        Assert.EndsWith("\ntool: error: argument --engine-option: expected 2 arguments\n", outcome.StandardError);
    }

    [TestMethod]
    public void FormatUsage_NargsTwo_RepeatsTheMetavar()
    {
        ArgumentParseOutcome outcome = CreateParser().Parse(["--bogus"], CsvcutParser.Console());

        Assert.StartsWith("usage: tool [-h] [--query QUERIES] [--prefix PREFIX]", outcome.StandardError);
        Assert.Contains("[--engine-option ENGINE_OPTION ENGINE_OPTION]", outcome.StandardError);
    }
}
