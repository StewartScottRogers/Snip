namespace Snip.ProgramStart;

/// <summary>Each command line is the one fzf 0.76.0 gave a program that prints <c>GetCommandLineW</c>.</summary>
[TestClass]
public sealed class GoWindowsCommandLineTests
{
    [TestMethod]
    [DataRow("list one", "probe -c \"list one\"")]
    [DataRow("a\"&b", "probe -c a\\\"&b")]
    [DataRow("x \"q\" y\\", "probe -c \"x \\\"q\\\" y\\\\\"")]
    [DataRow("a\\\"b\\", "probe -c a\\\\\\\"b\\")]
    [DataRow("a\n&b", "probe -c a\n&b")]
    [DataRow("", "probe -c \"\"")]
    [DataRow("a\tb", "probe -c \"a\tb\"")]
    public void Of_AnArgument_WritesItAsGoDoes(string argument, string expected) =>
        Assert.AreEqual(expected, GoWindowsCommandLine.Of(["probe", "-c", argument]));

    [TestMethod]
    public void Of_ANameWithABlank_QuotesItToo() => Assert.AreEqual("\"a b\" c", GoWindowsCommandLine.Of(["a b", "c"]));
}
