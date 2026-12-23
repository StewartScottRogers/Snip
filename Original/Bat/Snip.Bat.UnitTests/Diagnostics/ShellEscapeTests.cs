namespace Snip.Bat.Diagnostics;

/// <summary>The crate's own cases, and values bat's <c>--diagnostic</c> printed on Windows.</summary>
[TestClass]
public sealed class ShellEscapeTests
{
    [TestMethod]
    [DataRow("--aaa=bbb-ccc", "--aaa=bbb-ccc")]
    [DataRow("a^b&c%d", "a^b&c%d")]
    [DataRow("linker=gcc -L/foo -Wl,bar", "\"linker=gcc -L/foo -Wl,bar\"")]
    [DataRow("--features=\"default\"", "\"--features=\\\"default\\\"\"")]
    [DataRow(@"\path\to\my documents\", "\"\\path\\to\\my documents\\\\\"")]
    [DataRow("a\\\\\"b", "\"a\\\\\\\\\\\"b\"")]
    [DataRow("a\tb", "\"a\tb\"")]
    [DataRow("", "\"\"")]
    public void Escape_ForWindows_QuotesAsTheCrateDoes(string text, string expected)
    {
        Assert.AreEqual(expected, ShellEscape.Escape(text, unixShell: false));
    }

    [TestMethod]
    [DataRow("abcXYZ019-_=/,.+", "abcXYZ019-_=/,.+")]
    [DataRow("linker=gcc -L/foo -Wl,bar", "'linker=gcc -L/foo -Wl,bar'")]
    [DataRow("--features=\"default\"", "'--features=\"default\"'")]
    [DataRow("'!\\$`\\\\\n ", "''\\'''\\!'\\$`\\\\\n '")]
    [DataRow("é", "'é'")]
    [DataRow("", "''")]
    public void Escape_ForAUnixShell_QuotesAsTheCrateDoes(string text, string expected)
    {
        Assert.AreEqual(expected, ShellEscape.Escape(text, unixShell: true));
    }
}
