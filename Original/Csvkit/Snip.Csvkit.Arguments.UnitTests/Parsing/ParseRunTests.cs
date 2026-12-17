using System.Numerics;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>
/// Pins ArgumentParser._parse_known_args of CPython 3.14.11 (Lib/argparse.py lines 2058-2363):
/// option tuples, explicit arguments, nargs patterns, '--' and the defaults applied at the end.
/// </summary>
[TestClass]
public sealed class ParseRunTests
{
    [TestMethod]
    [DataRow(new[] { "-t=x" }, "argument -t/--tabs: ignored explicit argument 'x'", DisplayName = "short flag with =")]
    [DataRow(new[] { "--tabs=x" }, "argument -t/--tabs: ignored explicit argument 'x'", DisplayName = "long flag with =")]
    [DataRow(new[] { "--tabs=" }, "argument -t/--tabs: ignored explicit argument ''", DisplayName = "long flag with empty =")]
    [DataRow(new[] { "-t-" }, "argument -t/--tabs: ignored explicit argument '-'", DisplayName = "short flag then dash")]
    [DataRow(new[] { "x", "y", "-tQ" }, "unrecognized arguments: -Q", DisplayName = "combined unknown flag")]
    [DataRow(new[] { "--pair=a" }, "argument --pair: expected 2 arguments", DisplayName = "explicit argument for nargs 2")]
    [DataRow(new[] { "--one" }, "argument --one: expected 1 argument", DisplayName = "missing nargs 1")]
    [DataRow(new[] { "--many" }, "argument --many: expected at least one argument", DisplayName = "missing nargs +")]
    [DataRow(new[] { "--pair", "a", "--", "b" }, "argument --pair: expected 2 arguments", DisplayName = "-- stops an option")]
    [DataRow(new[] { "-t" }, "the following arguments are required: FIRST, second", DisplayName = "required positionals")]
    [DataRow(new[] { "--level", "5" }, "argument --level: invalid choice: '5' (choose from 'a', 'b')", DisplayName = "invalid string choice")]
    public void Parse_BadArguments_ReportsArgparseError(string[] arguments, string message)
    {
        ArgumentParser parser = CreateParser();

        ArgumentParseOutcome outcome = parser.Parse(arguments, CsvcutParser.Console());

        Assert.AreEqual(2, outcome.ExitCode);
        Assert.EndsWith("\ntool: error: " + message + "\n", outcome.StandardError);
    }

    [TestMethod]
    public void Parse_CombinedShortOptions_TakeFlagsThenValue()
    {
        ArgumentParser parser = CreateParser();

        ArgumentValues values = parser.Parse(["-tz", "5", "x", "y"], CsvcutParser.Console()).Values!;

        Assert.AreEqual(true, values["tabs"]);
        Assert.AreEqual(new BigInteger(5), values["size"]);
    }

    [TestMethod]
    [DataRow("-tz=7", DisplayName = "equals after the letter")]
    [DataRow("-tz7", DisplayName = "value after the letter")]
    public void Parse_CombinedShortOptionWithValue_TakesTheValue(string argument)
    {
        ArgumentParser parser = CreateParser();

        ArgumentValues values = parser.Parse([argument, "x", "y"], CsvcutParser.Console()).Values!;

        Assert.AreEqual(new BigInteger(7), values["size"]);
    }

    [TestMethod]
    public void Parse_DoubleDash_MakesLaterStringsOperands()
    {
        ArgumentParser parser = CreateParser();

        ArgumentValues values = parser.Parse(["x", "--", "-t", "--", "-z"], CsvcutParser.Console()).Values!;

        Assert.AreEqual("x", values["first"]);
        Assert.AreEqual("-t", values["second"]);
        CollectionAssert.AreEqual(new object?[] { "--", "-z" }, (List<object?>)values["rest"]!);
        Assert.AreEqual(false, values["tabs"]);
    }

    [TestMethod]
    public void Parse_OperandsBetweenOptions_FillPositionalsInOrder()
    {
        ArgumentParser parser = CreateParser();

        ArgumentValues values = parser.Parse(["x", "-t", "y", "--many", "m1", "m2", "--pair", "p", "q", "--one", "o"], CsvcutParser.Console()).Values!;

        Assert.AreEqual("x", values["first"]);
        Assert.AreEqual("y", values["second"]);
        CollectionAssert.AreEqual(new object?[] { "p", "q" }, (List<object?>)values["pair"]!);
        CollectionAssert.AreEqual(new object?[] { "o" }, (List<object?>)values["one"]!);
        Assert.IsEmpty((List<object?>)values["rest"]!);
    }

    [TestMethod]
    public void Parse_ManyOptionWithNoValue_StoresEmptyList()
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { OptionStrings = ["--any"], Nargs = ArgumentNargs.ZeroOrMore });

        ArgumentValues values = parser.Parse(["--any"], CsvcutParser.Console()).Values!;

        Assert.IsEmpty((List<object?>)values["any"]!);
    }

    [TestMethod]
    public void Parse_OptionalNargsWithoutValue_StoresConst()
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { OptionStrings = ["--text"], Nargs = ArgumentNargs.Optional, Const = "c" });
        parser.AddArgument(new Argument { OptionStrings = ["--number"], Nargs = ArgumentNargs.Optional, Type = ArgumentType.Int, Const = "4" });
        parser.AddArgument(new Argument { OptionStrings = ["--other"], Nargs = ArgumentNargs.Optional, Const = 9 });
        parser.AddArgument(new Argument { OptionStrings = ["--value"], Nargs = ArgumentNargs.Optional });

        ArgumentValues values = parser.Parse(["--text", "--number", "--other", "--value", "v"], CsvcutParser.Console()).Values!;

        Assert.AreEqual("c", values["text"]);
        Assert.AreEqual(new BigInteger(4), values["number"]);
        Assert.AreEqual(9, values["other"]);
        Assert.AreEqual("v", values["value"]);
    }

    [TestMethod]
    public void Parse_AbsentPositionalsAndOptions_TakeTheirDefaults()
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { Dest = "count", Nargs = ArgumentNargs.Optional, Type = ArgumentType.Int, Default = "3" });
        parser.AddArgument(new Argument { Dest = "size", Nargs = ArgumentNargs.Optional, Default = 8 });
        parser.AddArgument(new Argument { Dest = "names", Nargs = ArgumentNargs.ZeroOrMore, Default = "all" });
        parser.AddArgument(new Argument { OptionStrings = ["--width"], Type = ArgumentType.Int, Default = "12" });
        parser.AddArgument(new Argument { OptionStrings = ["--height"], Type = ArgumentType.Int, Default = "1" });
        parser.AddArgument(new Argument { OptionStrings = ["--alias"], Dest = "height", Default = "2" });

        ArgumentValues values = parser.Parse(["--height", "6"], CsvcutParser.Console()).Values!;

        Assert.AreEqual(new BigInteger(3), values["count"]);
        Assert.AreEqual(8, values["size"]);
        Assert.AreEqual("all", values["names"]);
        Assert.AreEqual(new BigInteger(12), values["width"]);
        Assert.AreEqual(new BigInteger(6), values["height"]);
    }

    [TestMethod]
    public void Parse_PositionalsWithCounts_TakeTheirStrings()
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { Dest = "pair", Nargs = ArgumentNargs.Exactly(2) });
        parser.AddArgument(new Argument { Dest = "more", Nargs = ArgumentNargs.OneOrMore });

        ArgumentValues values = parser.Parse(["a", "b", "c", "--", "d"], CsvcutParser.Console()).Values!;

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, (List<object?>)values["pair"]!);
        CollectionAssert.AreEqual(new object?[] { "c", "d" }, (List<object?>)values["more"]!);
    }

    [TestMethod]
    public void Parse_UnknownOptionBeforeOperand_KeepsBothAsExtras()
    {
        ArgumentParser parser = new("tool");

        ArgumentParseOutcome outcome = parser.Parse(["a", "--what", "b"], CsvcutParser.Console());

        Assert.EndsWith("tool: error: unrecognized arguments: a --what b\n", outcome.StandardError);
    }

    private static ArgumentParser CreateParser()
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { Dest = "first", Metavar = "FIRST" });
        parser.AddArgument(new Argument { Dest = "second" });
        parser.AddArgument(new Argument { Dest = "rest", Nargs = ArgumentNargs.ZeroOrMore });
        parser.AddArgument(new Argument { OptionStrings = ["-t", "--tabs"], Action = ArgumentAction.StoreTrue });
        parser.AddArgument(new Argument { OptionStrings = ["-z"], Dest = "size", Type = ArgumentType.Int });
        parser.AddArgument(new Argument { OptionStrings = ["--pair"], Nargs = ArgumentNargs.Exactly(2) });
        parser.AddArgument(new Argument { OptionStrings = ["--one"], Nargs = ArgumentNargs.Exactly(1) });
        parser.AddArgument(new Argument { OptionStrings = ["--many"], Nargs = ArgumentNargs.OneOrMore });
        parser.AddArgument(new Argument { OptionStrings = ["--level"], Choices = ["a", "b"] });
        return parser;
    }
}
