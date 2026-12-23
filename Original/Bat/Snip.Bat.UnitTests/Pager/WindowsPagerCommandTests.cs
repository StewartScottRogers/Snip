namespace Snip.Bat.Pager;

/// <summary>The cases of bat's own <c>split_command_windows</c> tests (src/pager.rs, MIT), and an unclosed single quote.</summary>
[TestClass]
public sealed class WindowsPagerCommandTests
{
    [TestMethod]
    [DataRow(@"C:\tools\less.exe", new[] { @"C:\tools\less.exe" })]
    [DataRow(@"C:\tools\less.exe -R", new[] { @"C:\tools\less.exe", "-R" })]
    [DataRow("\"C:\\Program Files\\Less\\less.exe\" -R", new[] { @"C:\Program Files\Less\less.exe", "-R" })]
    [DataRow(@"'C:\Program Files\Less\less.exe'", new[] { @"C:\Program Files\Less\less.exe" })]
    [DataRow("less --prompt=\"a b\" \"\"", new[] { "less", "--prompt=a b", "" })]
    [DataRow("  less   -R  ", new[] { "less", "-R" })]
    [DataRow("\"it's\"", new[] { "it's" })]
    [DataRow("", new string[0])]
    public void TrySplit_Command_KeepsBackslashesAndGroupsQuotedWords(string command, string[] expected)
    {
        bool split = WindowsPagerCommand.TrySplit(command, out List<string> words);

        Assert.IsTrue(split);
        CollectionAssert.AreEqual(expected, words);
    }

    [TestMethod]
    [DataRow("\"C:\\tools\\less.exe")]
    [DataRow("'foo")]
    public void TrySplit_UnclosedQuote_IsRefused(string command)
    {
        Assert.IsFalse(WindowsPagerCommand.TrySplit(command, out _));
    }
}
