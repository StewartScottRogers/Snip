using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Compares how a DSL parse or lexer error quotes the text it stopped at with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class LexerErrorDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("\\", "'\\\\'")]
    [DataRow("\u0001", "'\\x01'")]
    [DataRow("\a", "'\\a'")]
    [DataRow("\b", "'\\b'")]
    [DataRow("\v", "'\\v'")]
    [DataRow("\f", "'\\f'")]
    [DataRow("\u001b", "'\\x1b'")]
    [DataRow("\u007f", "'\\x7f'")]
    [DataRow("\u0080", "'\\u0080'")]
    [DataRow("\u009f", "'\\u009f'")]
    [DataRow("'", "'\\''")]
    [DataRow("\"", "'\"'")]
    [DataRow("`", "'`'")]
    public async Task Put_CharacterNoTokenStartsWith_IsQuotedAsMlrs(string character, string quoted)
    {
        ProcessResult result = await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", $"end{{print 1 {character} 2}}");

        Assert.EndsWith($"mlr: lexer error: lexer: unrecognized input {quoted}\n", Encoding.UTF8.GetString(result.StandardError.Span));
    }

    [TestMethod]
    [DataRow("\u00a0", "\\u00a0")]
    [DataRow("\u00e9", "\u00e9")]
    [DataRow("\u200b", "\\u200b")]
    [DataRow("\ue000", "\\ue000")]
    [DataRow("\ufeff", "\\ufeff")]
    [DataRow("\U0001F600", "\U0001F600")]
    [DataRow("\U000E0001", "\\U000e0001")]
    public async Task Put_UnexpectedNameOutsideAscii_IsQuotedAsMlrs(string name, string quoted)
    {
        ProcessResult result = await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", $"end{{print 1 {name} 2}}");

        Assert.EndsWith($"mlr: parse error: unexpected non_sigil_name (\"{quoted}\")\n", Encoding.UTF8.GetString(result.StandardError.Span));
    }
}
