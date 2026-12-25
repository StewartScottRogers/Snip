namespace Snip.ProgramStart;

/// <summary>The words between the quotation marks are what a batch file run by fd 10.5.2 got as its arguments, measured with <c>echo [%*]</c>.</summary>
[TestClass]
public sealed class RustBatchFileCommandLineTests
{
    [TestMethod]
    [DataRow(@"C:\a\tool.bat", true)]
    [DataRow(@"C:\a\TOOL.CMD", true)]
    [DataRow(@"C:\a\tool.bat. .", true)]
    [DataRow(@"C:\a\tool.bat.exe", false)]
    [DataRow("bat", false)]
    public void IsBatchFile_GoesByTheNameWindowsSees(string path, bool expected) => Assert.AreEqual(expected, RustBatchFileCommandLine.IsBatchFile(path));

    [TestMethod]
    [DataRow("./hit.txt", "./hit.txt")]
    [DataRow("a b", "\"a b\"")]
    [DataRow("", "\"\"")]
    [DataRow("a^b", "\"a^b\"")]
    [DataRow("a&b", "\"a&b\"")]
    [DataRow("x|y", "\"x|y\"")]
    [DataRow("!X!", "\"!X!\"")]
    [DataRow("(a)", "\"(a)\"")]
    [DataRow("a,b;c=d", "\"a,b;c=d\"")]
    [DataRow(@"a\b", @"a\b")]
    [DataRow(@"end\", @"""end\\""")]
    [DataRow("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [DataRow("\\\"x", "\"\\\\\"\"x\"")]
    [DataRow("%PATHEXT%", "\"%%cd:~,%PATHEXT%%cd:~,%\"")]
    [DataRow("é", "é")]
    [DataRow("\u0085", "\"\u0085\"")]
    [DataRow("\"&echo INJECTED&\"", "\"\"\"&echo INJECTED&\"\"\"")]
    public void ArgumentsFor_AnyArgument_LeavesCmdNothingToRun(string argument, string written) =>
        Assert.AreEqual($"/e:ON /v:OFF /d /c \"\"C:\\a b\\tool.bat\" x {written}\"", RustBatchFileCommandLine.ArgumentsFor(@"C:\a b\tool.bat", ["x", argument]));

    [TestMethod]
    [DataRow("a\nb")]
    [DataRow("a\rb")]
    [DataRow("a\0b")]
    public void ArgumentsFor_LineBreak_IsRefused(string argument) => Assert.IsNull(RustBatchFileCommandLine.ArgumentsFor(@"C:\tool.bat", [argument]));
}
