namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class MillerJoinLeftFileFormatTests
{
    [TestMethod]
    [DataRow(new[] { "--icsv", "--ojson", "join", "-i", "-j", "a", "-f", "in.csv", "in.csv" }, "mlr join: unrecognized input format \"-j\"\n", DisplayName = "unknown format")]
    [DataRow(new[] { "--icsv", "--ocsv", "join", "--ifs" }, "mlr: option \"--ifs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.\n", DisplayName = "missing value")]
    [DataRow(new[] { "--icsv", "join", "-i", "dkvp", "--ifs-regex", "(", "-j", "a", "-f", "in.csv", "in.csv" }, "mlr: error parsing regexp: missing closing ): `(`\n", DisplayName = "bad separator regex")]
    public void Join_BadLeftFileFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((1, string.Empty, expected), (exitCode, output, error));
    }

    [TestMethod]
    public void CheckFlags_NullFlags_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerJoinLeftFileFormat(new FakeMillerFiles().ReadText).CheckFlags(null!));
    }

    [TestMethod]
    public void CheckFlags_GoodFlags_GivesNoError()
    {
        Assert.IsNull(new MillerJoinLeftFileFormat(new FakeMillerFiles().ReadText).CheckFlags(["-i", "csv", "--ifs", ";"]));
    }
}
