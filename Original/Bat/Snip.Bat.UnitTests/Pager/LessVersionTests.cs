namespace Snip.Bat.Pager;

/// <summary>The cases of bat's own tests of src/less.rs (MIT).</summary>
[TestClass]
public sealed class LessVersionTests
{
    [TestMethod]
    [DataRow("less 487 (GNU regular expressions)\n", 487)]
    [DataRow("less 581.2 (PCRE2 regular expressions)\n", 581)]
    [DataRow("more from util-linux 2.34", null)]
    [DataRow("less x", null)]
    [DataRow("less 5", null)]
    public void Read_ProgramSucceeded_ReadsTheNumberFromItsOutput(string output, int? expected)
    {
        Assert.AreEqual(new LessVersion(expected, false), LessVersion.Read(new PagerVersionAnswer(true, output, "BusyBox v1")));
    }

    [TestMethod]
    [DataRow("pkg/less: unrecognized option '--version'\nBusyBox v1.35.0 (2022-04-21 10:38:11 EDT) multi-call binary.\n", true)]
    [DataRow("no such option\n", false)]
    public void Read_ProgramFailed_LooksForBusyBoxInItsErrors(string error, bool expected)
    {
        Assert.AreEqual(new LessVersion(null, expected), LessVersion.Read(new PagerVersionAnswer(false, "less 487 (", error)));
    }

    [TestMethod]
    public void Read_ProgramNotStarted_KnowsNothing()
    {
        Assert.AreEqual(new LessVersion(null, false), LessVersion.Read(null));
    }
}
