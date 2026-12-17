using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>
/// Pins HelpFormatter of CPython 3.14.11 (Lib/argparse.py lines 161-710): colours, nargs
/// formats, help expansion, a long prog's usage and the width shutil.get_terminal_size gives.
/// </summary>
[TestClass]
public sealed class HelpFormatterTests
{
    [TestMethod]
    public void FormatHelp_ForceColor_ColoursUsageHeadingsAndInvocations()
    {
        ArgumentParser parser = new("prog");
        parser.AddArgument(new Argument { Dest = "src", Help = "the source" });
        parser.AddArgument(new Argument { OptionStrings = ["-v", "--verbose"], Action = ArgumentAction.StoreTrue, Help = "be loud" });
        parser.AddArgument(new Argument { OptionStrings = ["--out"], Metavar = "PATH", Help = "write" });
        ArgumentParserConsole console = new(name => name == "FORCE_COLOR" ? "1" : null, false, 0);

        string help = parser.Parse(["-h"], console).StandardOutput;

        Assert.AreEqual(
            "\u001b[1;34musage: \u001b[0m\u001b[1;35mprog\u001b[0m [\u001b[32m-h\u001b[0m] [\u001b[32m-v\u001b[0m] [\u001b[36m--out \u001b[33mPATH\u001b[0m] \u001b[32msrc\u001b[0m\n"
            + "\n\u001b[1;34mpositional arguments:\u001b[0m\n"
            + "  \u001b[1;32msrc\u001b[0m            the source\n"
            + "\n\u001b[1;34moptions:\u001b[0m\n"
            + "  \u001b[1;32m-h\u001b[0m, \u001b[1;36m--help\u001b[0m     show this help message and exit\n"
            + "  \u001b[1;32m-v\u001b[0m, \u001b[1;36m--verbose\u001b[0m  be loud\n"
            + "  \u001b[1;36m--out\u001b[0m \u001b[1;33mPATH\u001b[0m     write\n",
            help);
    }

    [TestMethod]
    public void FormatHelp_NargsChoicesAndExpandedHelp_FormatsAsArgparse()
    {
        ArgumentParser parser = new("p") { Epilog = "Ends %(prog)s here." };
        parser.AddArgument(new Argument { OptionStrings = ["--opt"], Nargs = ArgumentNargs.Optional });
        parser.AddArgument(new Argument { OptionStrings = ["--star"], Nargs = ArgumentNargs.ZeroOrMore, Help = "   " });
        parser.AddArgument(new Argument { OptionStrings = ["--plus"], Nargs = ArgumentNargs.OneOrMore, Metavar = "N", Type = ArgumentType.Int, Default = 7, Help = "%(prog)s %(dest)s %(default)s %(metavar)s %(type)s %(choices)s 100%%" });
        parser.AddArgument(new Argument { OptionStrings = ["--two"], Nargs = ArgumentNargs.Exactly(2), Choices = ["x", "y"], Help = "%(choices)s" });
        parser.AddArgument(new Argument { OptionStrings = ["--a-very-long-option-name"], Help = "long" });

        string help = parser.Parse(["-h"], CsvcutParser.Console()).StandardOutput;

        Assert.AreEqual(
            "usage: p [-h] [--opt [OPT]] [--star [STAR ...]] [--plus N [N ...]]\n"
            + "         [--two {x,y} {x,y}]\n"
            + "         [--a-very-long-option-name A_VERY_LONG_OPTION_NAME]\n"
            + "\n"
            + "options:\n"
            + "  -h, --help            show this help message and exit\n"
            + "  --opt [OPT]\n"
            + "  --star [STAR ...]     \n"
            + "  --plus N [N ...]      p plus 7 N int None 100%\n"
            + "  --two {x,y} {x,y}     x, y\n"
            + "  --a-very-long-option-name A_VERY_LONG_OPTION_NAME\n"
            + "                        long\n"
            + "\n"
            + "Ends p here.\n",
            help);
    }

    [TestMethod]
    public void FormatUsage_LongProgThatFitsOnOneMoreLine_PutsProgAlone()
    {
        ArgumentParser parser = new("a-very-long-program");
        parser.AddArgument(new Argument { OptionStrings = ["--flag"], Action = ArgumentAction.StoreTrue });
        parser.AddArgument(new Argument { Dest = "file" });

        string usage = parser.Error("x", CsvcutParser.Console("30")).StandardError;

        Assert.AreEqual("usage: a-very-long-program\n       [-h] [--flag] file\na-very-long-program: error: x\n", usage);
    }

    [TestMethod]
    public void FormatUsage_LongProgWithManyParts_WrapsOptionsAndPositionalsApart()
    {
        ArgumentParser parser = new("a-very-long-program");
        parser.AddArgument(new Argument { OptionStrings = ["--alpha-option"], Action = ArgumentAction.StoreTrue });
        parser.AddArgument(new Argument { OptionStrings = ["--beta-option"], Action = ArgumentAction.StoreTrue });
        parser.AddArgument(new Argument { Dest = "file" });

        string usage = parser.Error("x", CsvcutParser.Console("30")).StandardError;

        Assert.AreEqual("usage: a-very-long-program\n       [-h] [--alpha-option]\n       [--beta-option]\n       file\na-very-long-program: error: x\n", usage);
    }

    [TestMethod]
    [DataRow("abc", 40, "40", DisplayName = "invalid COLUMNS uses the terminal")]
    [DataRow("0", 0, null, DisplayName = "no width falls back to 80")]
    [DataRow(" 99_999_999_999 ", 0, "1000000", DisplayName = "a huge COLUMNS")]
    public void FormatHelp_Columns_TakesShutilsWidth(string columns, int terminalColumns, string? sameAs)
    {
        ArgumentParser parser = CsvcutParser.Create();
        ArgumentParserConsole console = new(name => name == "COLUMNS" ? columns : null, false, terminalColumns);

        string help = parser.Parse(["-h"], console).StandardOutput;

        Assert.AreEqual(parser.Parse(["-h"], CsvcutParser.Console(sameAs)).StandardOutput, help);
    }

    [TestMethod]
    public void FormatHelp_UnknownHelpKey_Throws()
    {
        ArgumentParser parser = new("p");
        parser.AddArgument(new Argument { OptionStrings = ["--x"], Help = "%(nargs)s" });

        Assert.ThrowsExactly<KeyNotFoundException>(() => parser.Parse(["-h"], CsvcutParser.Console()));
    }

    [TestMethod]
    public void FormatVersion_UnknownKey_Throws()
    {
        ArgumentParser parser = new("p");
        parser.AddArgument(new Argument { OptionStrings = ["--version"], Action = ArgumentAction.Version, Version = "%(prog)s %(version)s" });

        Assert.ThrowsExactly<KeyNotFoundException>(() => parser.Parse(["--version"], CsvcutParser.Console()));
    }

    [TestMethod]
    public void FormatVersion_LongText_WrapsAndKeepsDefaultHelp()
    {
        ArgumentParser parser = new("p") { Description = "Does things." };
        parser.AddArgument(new Argument { OptionStrings = ["--version"], Action = ArgumentAction.Version, Version = "version   one\ttwo" });

        string version = parser.Parse(["--version"], CsvcutParser.Console()).StandardOutput;
        string help = parser.Parse(["-h"], CsvcutParser.Console()).StandardOutput;

        Assert.AreEqual("version one two\n", version);
        Assert.AreEqual(
            "usage: p [-h] [--version]\n\nDoes things.\n\noptions:\n  -h, --help  show this help message and exit\n  --version   show program's version number and exit\n",
            help);
    }
}
