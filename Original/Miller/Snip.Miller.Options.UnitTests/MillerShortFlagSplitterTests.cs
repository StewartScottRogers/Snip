namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerShortFlagSplitterTests
{
    [TestMethod]
    [DataRow("-nI", "-n|-I")]
    [DataRow("-n4", "-n|4")]
    [DataRow("-ab12c", "-a|-b|12c")]
    [DataRow("-5", "-5")]
    [DataRow("--ifs=;", "--ifs|;")]
    [DataRow("--ifs==", "--ifs|=")]
    [DataRow("--ifs=", "--ifs=")]
    [DataRow("-n-x", "-n-x")]
    [DataRow("$x=1", "$x=1")]
    public void Split_Argument_GivesUpstreamGetoptify(string argument, string expected)
    {
        Assert.AreEqual(expected, string.Join('|', MillerShortFlagSplitter.Split([argument])));
    }
}
