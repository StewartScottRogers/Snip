namespace Snip.ProgramStart;

[TestClass]
public sealed class WindowsCommandLineTests
{
    [TestMethod]
    [DataRow("snip data cat a.csv", 2, "cat a.csv")]
    [DataRow("snip  data \t cat   a.csv  ", 2, "cat   a.csv  ")]
    [DataRow("\"C:\\Program Files\\snip.exe\" data cat", 1, "cat")]
    [DataRow("\"C:\\folder\\\" data cat", 1, "cat", DisplayName = "a backslash escapes nothing in the program's name")]
    [DataRow("dotnet snip.dll data cat", 1, "cat")]
    [DataRow("snip data put \"$a = \\\"x y\\\"\" b", 2, "\"$a = \\\"x y\\\"\" b", DisplayName = "escaped quotes")]
    [DataRow("snip data \"a b\\\\\" c", 1, "c", DisplayName = "escaped backslash before the closing quote")]
    [DataRow("snip data \"a \"\" b\" c", 1, "c", DisplayName = "doubled quote")]
    [DataRow("snip data a\\ b", 1, "b", DisplayName = "a backslash before a blank is itself")]
    [DataRow("snip data a\\", 1, "a\\", DisplayName = "backslash at the end")]
    [DataRow("snip data \"a b", 1, "\"a b", DisplayName = "quote without its end")]
    [DataRow("snip data", 0, "")]
    [DataRow("snip", 3, "snip", DisplayName = "fewer arguments than asked for")]
    public void LastArguments_CommandLine_StartsAtTheFirstOfThem(string commandLine, int count, string expected) =>
        Assert.AreEqual(expected, WindowsCommandLine.LastArguments(commandLine, count));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void OfThisProcess_OnWindows_GivesTheProgramAndItsArguments() => Assert.IsFalse(string.IsNullOrWhiteSpace(WindowsCommandLine.OfThisProcess()));
}
