using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>Pins the defaults argparse's add_argument fills in (Lib/argparse.py lines 1506-1692).</summary>
[TestClass]
public sealed class ParserActionTests
{
    [TestMethod]
    [DataRow(new[] { "-x" }, "x", DisplayName = "short option only")]
    [DataRow(new[] { "-d", "--dry-run" }, "dry_run", DisplayName = "first long option")]
    public void Dest_NoneGiven_InfersFromOptionStrings(string[] options, string dest)
    {
        ParserAction action = new(new Argument { OptionStrings = options });

        Assert.AreEqual(dest, action.Dest);
        Assert.AreEqual(string.Join('/', options), action.Name);
    }

    [TestMethod]
    public void Constructor_Actions_FillArgparseDefaults()
    {
        ParserAction storeFalse = new(new Argument { OptionStrings = ["-b"], Action = ArgumentAction.StoreFalse, Nargs = ArgumentNargs.OneOrMore });
        ParserAction help = new(new Argument { OptionStrings = ["-h"], Action = ArgumentAction.Help });
        ParserAction positional = new(new Argument { Dest = "file", Nargs = ArgumentNargs.OneOrMore });

        Assert.AreEqual(true, storeFalse.Default);
        Assert.IsTrue(storeFalse.TakesNoStrings);
        Assert.IsNull(help.Dest);
        Assert.IsNull(help.Default);
        Assert.AreEqual(string.Empty, help.Version);
        Assert.IsTrue(positional.Required);
        Assert.AreEqual("file", positional.Name);
    }
}
