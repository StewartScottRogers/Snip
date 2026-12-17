using Snip.Fd.Filters;

namespace Snip.Fd.Options;

[TestClass]
public sealed class OwnerValueParserTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    private static FdParseResult ParseOnUnix(params string[] arguments) =>
        FdCommandLineParser.Parse(arguments, "fd", unix: true, new FakeAccounts());

    private static void AssertError(string expected, params string[] arguments)
    {
        FdParseResult result = ParseOnUnix(arguments);

        Assert.IsNull(result.Options);
        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(expected, result.ErrorText);
    }

    [TestMethod]
    public void Parse_NumericUserAndGroup_ReachTheOwnerFilter()
    {
        FdOptions options = ParseOnUnix("-o", "1000:!50").Options!;

        Assert.AreEqual(new OwnerFilter(new OwnerCheck(1000, false), new OwnerCheck(50, true)), options.Owner);
    }

    [TestMethod]
    [DataRow(new[] { "--owner", "alice" })]
    [DataRow(new[] { "--owner=alice" })]
    [DataRow(new[] { "-oalice" })]
    [DataRow(new[] { "-o", "7", "-o", "alice" })]
    public void Parse_UserName_IsResolvedAndTheLastValueWins(string[] arguments)
    {
        FdOptions options = ParseOnUnix(arguments).Options!;

        Assert.AreEqual(new OwnerFilter(new OwnerCheck(1001, false), null), options.Owner);
    }

    [TestMethod]
    [DataRow(":")]
    [DataRow("")]
    public void Parse_ValueThatChecksNothing_LeavesNoOwnerFilter(string value)
    {
        FdParseResult result = ParseOnUnix("--owner", value);

        Assert.IsNotNull(result.Options);
        Assert.IsNull(result.Options.Owner);
    }

    [TestMethod]
    public void Parse_UnknownUserName_GivesClapsInvalidValueError()
    {
        AssertError("error: invalid value 'x' for '--owner <user:group>': 'x' is not a recognized user name" + Footer, "-o", "x");
    }

    [TestMethod]
    public void Parse_UnknownGroupName_GivesClapsInvalidValueError()
    {
        AssertError("error: invalid value ':nogroup' for '--owner <user:group>': 'nogroup' is not a recognized group name" + Footer, "--owner", ":nogroup");
    }

    [TestMethod]
    public void Parse_TwoColons_GivesClapsInvalidValueError()
    {
        AssertError(
            "error: invalid value 'a:b:c' for '--owner <user:group>': more than one ':' present in owner string 'a:b:c'. See 'fd --help'." + Footer,
            "-o",
            "a:b:c");
    }

    [TestMethod]
    public void Parse_InvalidEarlierValue_IsRefusedThoughALaterOneWouldWin()
    {
        AssertError("error: invalid value 'x' for '--owner <user:group>': 'x' is not a recognized user name" + Footer, "-o", "x", "-o", "0");
    }

    [TestMethod]
    [DataRow(new[] { "-o", "-1" })]
    [DataRow(new[] { "--owner" })]
    public void Parse_NoValueOrOneThatLooksLikeAnOption_GivesValueRequired(string[] arguments)
    {
        AssertError("error: a value is required for '--owner <user:group>' but none was supplied" + Footer, arguments);
    }

    [TestMethod]
    public void Parse_OwnerOnWindowsBuild_IsUnknownEvenWithAValue()
    {
        FdParseResult result = FdCommandLineParser.Parse(["-o", "0", "--owner=0"], "fd.exe", unix: false, new FakeAccounts());

        Assert.IsNull(result.Options);
        StringAssert.StartsWith(result.ErrorText, "error: unexpected argument '-o' found");
    }

    [TestMethod]
    public void Parse_LongOwnerOnWindowsBuild_IsUnknown()
    {
        FdParseResult result = FdCommandLineParser.Parse(["--owner=0"], "fd.exe", unix: false, new FakeAccounts());

        StringAssert.StartsWith(result.ErrorText, "error: unexpected argument '--owner' found");
    }

    private sealed class FakeAccounts : IAccountLookup
    {
        public bool TryGetUserId(string name, out uint userId)
        {
            userId = 1001;
            return name == "alice";
        }

        public bool TryGetGroupId(string name, out uint groupId)
        {
            groupId = 2002;
            return name == "staff";
        }
    }
}
