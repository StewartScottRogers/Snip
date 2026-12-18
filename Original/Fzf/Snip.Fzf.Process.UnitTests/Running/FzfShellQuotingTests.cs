namespace Snip.Fzf.Process.Running;

/// <summary>
/// How fzf 0.76.0 quotes a placeholder's text, measured on 2026-12-18 by running <c>execute(true {q})</c>
/// with awkward queries through logging shells: the Linux binary in WSL for POSIX, fish and Nushell, the
/// Windows binary for cmd, PowerShell, pwsh, Nushell and unrecognised shells.
/// </summary>
[TestClass]
public sealed class FzfShellQuotingTests
{
    private const string AwkwardQuery = "a'b \"c\" $d e\\f & | < > ( ) ^ % ! @ x\\\" y\\\\";

    [TestMethod]
    public void Quote_Posix_WrapsInSingleQuotesAndEscapesThem()
    {
        string quoted = FzfShellQuoting.Quote(FzfShellKind.Posix, "a'b $c \"d\" e\\f");

        Assert.AreEqual("'a'\\''b $c \"d\" e\\f'", quoted);
    }

    [TestMethod]
    public void Quote_PosixNewline_KeepsItInsideQuotes()
    {
        Assert.AreEqual("'a\nb'", FzfShellQuoting.Quote(FzfShellKind.Posix, "a\nb"));
    }

    [TestMethod]
    public void Quote_PosixOnWindows_IsTheSameAsOnUnix()
    {
        Assert.AreEqual("'a'\\''b \"c\" $d e\\f & | < > ( ) ^ % ! @ x\\\" y\\\\'", FzfShellQuoting.Quote(FzfShellKind.Posix, AwkwardQuery));
    }

    [TestMethod]
    public void Quote_Fish_EscapesQuoteAndBackslash()
    {
        Assert.AreEqual("'a\\'b\\\\c'", FzfShellQuoting.Quote(FzfShellKind.Fish, "a'b\\c"));
    }

    [TestMethod]
    public void Quote_Nushell_WrapsInDoubleQuotesAndEscapesThem()
    {
        Assert.AreEqual("\"a'b\\\\c\\\"d\"", FzfShellQuoting.Quote(FzfShellKind.Nushell, "a'b\\c\"d"));
    }

    [TestMethod]
    [DataRow(FzfShellKind.WindowsPowerShell)]
    [DataRow(FzfShellKind.Pwsh)]
    public void Quote_PowerShell_DoublesSingleQuotesAndBackslashesDoubleQuotes(FzfShellKind kind)
    {
        Assert.AreEqual("'a''b \\\"c\\\" $d e\\f & | < > ( ) ^ % ! @ x\\\\\" y\\\\'", FzfShellQuoting.Quote(kind, AwkwardQuery));
    }

    [TestMethod]
    public void Quote_Cmd_EscapesQuotesAndCaretsSpecialCharacters()
    {
        string quoted = FzfShellQuoting.Quote(FzfShellKind.Cmd, AwkwardQuery);

        Assert.AreEqual("^\"a'b \\^\"c\\^\" $d e\\f ^& ^| ^< ^> ^( ^) ^^ ^% ^! @ x\\\\\\^\" y\\\\\\\\^\"", quoted);
    }

    [TestMethod]
    public void Quote_CmdDoubleQuote_EscapesIt()
    {
        Assert.AreEqual("^\"a\\^\"b^\"", FzfShellQuoting.Quote(FzfShellKind.Cmd, "a\"b"));
    }

    [TestMethod]
    public void Quote_CmdBackslashesBeforeLetter_StayAsTheyAre()
    {
        Assert.AreEqual("^\".git\\refs\\x^\"", FzfShellQuoting.Quote(FzfShellKind.Cmd, ".git\\refs\\x"));
    }

    [TestMethod]
    public void Quote_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfShellQuoting.Quote(FzfShellKind.Posix, null!));
    }
}
