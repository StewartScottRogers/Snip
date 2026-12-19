namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// The escapes of Go's <c>lib.UnbackslashStringLiteral</c> that Miller's lexer never lets through
/// (<c>\U</c>, an unknown letter, a trailing backslash), so no measured program reaches them: these
/// rows follow the Go source line by line. The escapes a program can write are pinned by the
/// measured tests.
/// </summary>
[TestClass]
public sealed class DslStringLiteralsTests
{
    [TestMethod]
    [DataRow("a\\", "a\\")]
    [DataRow("\\U0001F600", "\U0001F600")]
    [DataRow("\\U00110000", "\\U00110000")]
    [DataRow("\\U0000D800", "\\U0000D800")]
    [DataRow("\\U0001F60", "\\U0001F60")]
    [DataRow("\\u00e9", "\u00e9")]
    [DataRow("\\u12g4", "\\u12g4")]
    [DataRow("\\q", "\\q")]
    [DataRow("\\101\\x41\\X41", "AAA")]
    [DataRow("\\x4", "\\x4")]
    public void UnbackslashFollowsGo(string input, string expected)
    {
        Assert.AreEqual(expected, DslStringLiterals.Unbackslash(input));
    }
}
