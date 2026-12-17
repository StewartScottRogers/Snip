namespace Snip.Miller.Dsl.Parser;

[TestClass]
public sealed class DslLexerTests
{
    [TestMethod]
    [DataRow("${a\\}", "braced_field_name", "${a\\}")]
    [DataRow("${a\\}b", "braced_field_name", "${a\\}")]
    [DataRow("${\\{}", "braced_field_name", "${\\{}")]
    [DataRow("@{a b}", "braced_oosvar_name", "@{a b}")]
    [DataRow("@{a\u00e9}", "braced_oosvar_name", "@{a\u00e9}")]
    [DataRow("$*x", "full_srec", "$*")]
    [DataRow("@*", "full_oosvar", "@*")]
    [DataRow("$9a", "field_name", "$9a")]
    [DataRow("0x", "int_literal", "0")]
    [DataRow("0o8", "int_literal", "0")]
    [DataRow("0", "int_literal", "0")]
    [DataRow("0x1e5", "int_literal", "0x1e5")]
    [DataRow("1e+", "int_literal", "1")]
    [DataRow("1e", "int_literal", "1")]
    [DataRow("1.e-3", "float_literal", "1.e-3")]
    [DataRow(".e5", "op_dot", ".")]
    [DataRow("..5", "op_dot", ".")]
    [DataRow("%%%panic%%", "op_percent", "%")]
    [DataRow("%=", "op_percent_equals", "%=")]
    [DataRow("???=", "op_empty_coalesce_equals", "???=")]
    [DataRow("b\"\\q\"", "non_sigil_name", "b")]
    [DataRow("b", "non_sigil_name", "b")]
    [DataRow("b\"", "non_sigil_name", "b")]
    [DataRow("\"\\101\\1234\"", "string_literal", "\"\\101\\1234\"")]
    [DataRow("emit1x", "non_sigil_name", "emit1x")]
    [DataRow("FILENUM", "ctx_FILENUM", "FILENUM")]
    [DataRow("#", "EOF", "")]
    public void Next_Text_GivesTheLongestFirstToken(string text, string expectedType, string expectedText)
    {
        DslToken token = new DslLexer(text).Next();

        Assert.AreEqual(new DslToken(expectedType, expectedText), token);
    }

    [TestMethod]
    [DataRow("${")]
    [DataRow("${a")]
    [DataRow("${a\"}")]
    [DataRow("$")]
    [DataRow("@")]
    [DataRow("@{}")]
    [DataRow("\"")]
    [DataRow("\"\\")]
    [DataRow("\"\\u12\"")]
    [DataRow("\"\\x4\"")]
    [DataRow("\"\\X\"")]
    [DataRow("\"\\z\"")]
    [DataRow("\"a\u0001\"")]
    [DataRow("`")]
    public void Next_UnreadableInput_GivesALexerErrorTokenHoldingItsFirstCharacter(string text)
    {
        DslLexer lexer = new(text);

        DslToken token = lexer.Next();

        Assert.AreEqual(new DslToken(DslToken.LexerErrorType, text[..1]), token);
        Assert.AreEqual(DslToken.EndOfInputType, lexer.Next().Type);
    }
}
