namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerMainFlagsTests
{
    private static readonly Func<string, MillerFileRead> NoFiles = path => MillerFileRead.Failure($"open {path}: no such file or directory");

    [TestMethod]
    public void Parse_MainFlagWithValue_SetsTheOptionAndGivesTheIndexAfterIt()
    {
        MillerOptions options = new();

        MillerMainFlagParse parse = MillerMainFlags.Parse(["join", "--ifs", ";", "-i", "csv"], 1, options, NoFiles);
        MillerMainFlagParse format = MillerMainFlags.Parse(["join", "--ifs", ";", "-i", "csv"], 3, options, NoFiles);

        Assert.AreEqual(MillerMainFlagParse.Taken(3), parse);
        Assert.AreEqual(MillerMainFlagParse.Taken(5), format);
        Assert.AreEqual(";", options.Reader.Ifs);
        Assert.AreEqual("csv", options.Reader.InputFileFormat);
    }

    [TestMethod]
    public void Parse_NameNoMainFlagHas_SaysSo()
    {
        MillerMainFlagParse parse = MillerMainFlags.Parse(["put", "-q"], 1, new MillerOptions(), NoFiles);

        Assert.IsFalse(parse.IsMainFlag);
        Assert.IsNull(parse.ErrorMessage);
    }

    [TestMethod]
    public void Parse_MainFlagMissingItsValue_GivesMillersMessage()
    {
        MillerMainFlagParse parse = MillerMainFlags.Parse(["put", "--ofs"], 1, new MillerOptions(), NoFiles);

        Assert.IsTrue(parse.IsMainFlag);
        Assert.AreEqual("mlr: option \"--ofs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", parse.ErrorMessage);
    }

    [TestMethod]
    public void Parse_FlagThatAsksForInformation_IsTakenAlone()
    {
        MillerMainFlagParse parse = MillerMainFlags.Parse(["put", "--list-color-names", "x"], 1, new MillerOptions(), NoFiles);

        Assert.AreEqual(MillerMainFlagParse.Taken(2), parse);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerMainFlags.Parse(null!, 0, new MillerOptions(), NoFiles));
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerMainFlags.Parse([], 0, null!, NoFiles));
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerMainFlags.Parse([], 0, new MillerOptions(), null!));
    }
}
