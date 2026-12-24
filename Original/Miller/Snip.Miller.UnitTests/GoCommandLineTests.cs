namespace Snip.Miller;

/// <summary>The rules of Go 1's <c>syscall.EscapeArg</c>.</summary>
[TestClass]
public sealed class GoCommandLineTests
{
    [TestMethod]
    [DataRow("type", "type")]
    [DataRow("", "\"\"")]
    [DataRow("sort /r", "\"sort /r\"")]
    [DataRow("a\tb", "\"a\tb\"")]
    [DataRow("type \"sp ace\"", "\"type \\\"sp ace\\\"\"")]
    [DataRow("echo\"q\"", "echo\\\"q\\\"")]
    [DataRow(@"a\b", @"a\b")]
    [DataRow(@"a b\", @"""a b\\""")]
    [DataRow(@"b\", @"b\")]
    [DataRow("a\\\\\"b", "a\\\\\\\\\\\"b")]
    [DataRow("a\nb", "a\nb")]
    public void Join_Argument_IsEscapedAsGoDoes(string argument, string expected) =>
        Assert.AreEqual(@"C:\cmd.exe /c " + expected, GoCommandLine.Join(@"C:\cmd.exe", "/c", argument));
}
