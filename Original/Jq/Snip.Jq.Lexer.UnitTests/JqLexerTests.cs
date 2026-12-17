namespace Snip.Jq.Lexer;

[TestClass]
public sealed class JqLexerTests
{
    [TestMethod]
    [DataRow("as", JqTokenKind.As)]
    [DataRow("import", JqTokenKind.Import)]
    [DataRow("include", JqTokenKind.Include)]
    [DataRow("module", JqTokenKind.Module)]
    [DataRow("def", JqTokenKind.Def)]
    [DataRow("if", JqTokenKind.If)]
    [DataRow("then", JqTokenKind.Then)]
    [DataRow("else", JqTokenKind.Else)]
    [DataRow("elif", JqTokenKind.ElseIf)]
    [DataRow("and", JqTokenKind.And)]
    [DataRow("or", JqTokenKind.Or)]
    [DataRow("end", JqTokenKind.End)]
    [DataRow("reduce", JqTokenKind.Reduce)]
    [DataRow("foreach", JqTokenKind.Foreach)]
    [DataRow("try", JqTokenKind.Try)]
    [DataRow("catch", JqTokenKind.Catch)]
    [DataRow("label", JqTokenKind.Label)]
    [DataRow("break", JqTokenKind.Break)]
    public void Tokenize_Keyword_GivesKeywordWithoutValue(string program, JqTokenKind expected)
    {
        JqToken token = JqLexer.Tokenize(program).Tokens[0];

        Assert.AreEqual(expected, token.Kind);
        Assert.AreEqual(program, token.Text);
        Assert.IsNull(token.Value);
    }

    [TestMethod]
    [DataRow("reducex")]
    [DataRow("if_")]
    [DataRow("as1")]
    [DataRow("a::b")]
    [DataRow("if::then")]
    [DataRow("_")]
    public void Tokenize_LongerWordThanKeyword_GivesIdentifier(string program)
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize(program).Tokens;

        Assert.AreEqual(JqTokenKind.Identifier, tokens[0].Kind);
        Assert.AreEqual(program, tokens[0].Value);
        Assert.AreEqual(JqTokenKind.EndOfFile, tokens[1].Kind);
    }

    [TestMethod]
    public void Tokenize_QualifierWithoutName_StopsBeforeColons()
    {
        string kinds = KindsOf("a:: b");

        Assert.AreEqual("Identifier Colon Colon Identifier", kinds);
    }

    [TestMethod]
    [DataRow("?//", JqTokenKind.Alternation)]
    [DataRow("//=", JqTokenKind.DefinedOrAssign)]
    [DataRow("!=", JqTokenKind.NotEqual)]
    [DataRow("==", JqTokenKind.Equal)]
    [DataRow("//", JqTokenKind.DefinedOr)]
    [DataRow("|=", JqTokenKind.UpdateAssign)]
    [DataRow("+=", JqTokenKind.AddAssign)]
    [DataRow("-=", JqTokenKind.SubtractAssign)]
    [DataRow("*=", JqTokenKind.MultiplyAssign)]
    [DataRow("/=", JqTokenKind.DivideAssign)]
    [DataRow("%=", JqTokenKind.ModuloAssign)]
    [DataRow("<=", JqTokenKind.LessOrEqual)]
    [DataRow(">=", JqTokenKind.GreaterOrEqual)]
    [DataRow("..", JqTokenKind.Recurse)]
    [DataRow(".", JqTokenKind.Dot)]
    [DataRow("?", JqTokenKind.Question)]
    [DataRow("=", JqTokenKind.Assign)]
    [DataRow(";", JqTokenKind.Semicolon)]
    [DataRow(",", JqTokenKind.Comma)]
    [DataRow(":", JqTokenKind.Colon)]
    [DataRow("|", JqTokenKind.Pipe)]
    [DataRow("+", JqTokenKind.Plus)]
    [DataRow("-", JqTokenKind.Minus)]
    [DataRow("*", JqTokenKind.Star)]
    [DataRow("/", JqTokenKind.Slash)]
    [DataRow("%", JqTokenKind.Percent)]
    [DataRow("$", JqTokenKind.Dollar)]
    [DataRow("<", JqTokenKind.Less)]
    [DataRow(">", JqTokenKind.Greater)]
    public void Tokenize_Operator_GivesOneToken(string program, JqTokenKind expected)
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize(program).Tokens;

        Assert.HasCount(2, tokens);
        Assert.AreEqual(expected, tokens[0].Kind);
        Assert.AreEqual(program, tokens[0].Text);
    }

    [TestMethod]
    public void Tokenize_AlternationBeforeDefinedOr_TakesLongestMatch()
    {
        string kinds = KindsOf("?///=");

        Assert.AreEqual("Alternation DivideAssign", kinds);
    }

    [TestMethod]
    public void Tokenize_Brackets_OpenAndCloseInPairs()
    {
        string kinds = KindsOf("([{}])");

        Assert.AreEqual("LeftParenthesis LeftBracket LeftBrace RightBrace RightBracket RightParenthesis", kinds);
    }

    [TestMethod]
    [DataRow(")")]
    [DataRow("]")]
    [DataRow("}")]
    public void Tokenize_CloserAtTopLevel_GivesInvalidCharacter(string program)
    {
        string kinds = KindsOf(program);

        Assert.AreEqual("InvalidCharacter", kinds);
    }

    [TestMethod]
    public void Tokenize_MismatchedCloser_GivesInvalidCharacterAndKeepsTheBracketOpen()
    {
        string kinds = KindsOf("(1])");

        Assert.AreEqual("LeftParenthesis Number InvalidCharacter RightParenthesis", kinds);
    }

    [TestMethod]
    [DataRow(".foo", "foo")]
    [DataRow("._a1", "_a1")]
    public void Tokenize_FieldName_GivesFieldWithName(string program, string name)
    {
        JqToken token = JqLexer.Tokenize(program).Tokens[0];

        Assert.AreEqual(JqTokenKind.Field, token.Kind);
        Assert.AreEqual(name, token.Value);
    }

    [TestMethod]
    public void Tokenize_FieldDoesNotTakeQualifier_StopsAtColons()
    {
        string kinds = KindsOf(".a::b");

        Assert.AreEqual("Field Colon Colon Identifier", kinds);
    }

    [TestMethod]
    public void Tokenize_QuotedFieldName_GivesDotThenString()
    {
        string kinds = KindsOf(".a.\"b\".c");

        Assert.AreEqual("Field Dot StringStart StringText StringEnd Field", kinds);
    }

    [TestMethod]
    public void Tokenize_RecurseThenName_GivesRecurseAndIdentifier()
    {
        string kinds = KindsOf("..a");

        Assert.AreEqual("Recurse Identifier", kinds);
    }

    [TestMethod]
    [DataRow("$x", "x")]
    [DataRow("$__loc__x", "__loc__x")]
    [DataRow("$a::b", "a::b")]
    [DataRow("$__loc", "__loc")]
    public void Tokenize_DollarName_GivesBindingWithName(string program, string name)
    {
        JqToken token = JqLexer.Tokenize(program).Tokens[0];

        Assert.AreEqual(JqTokenKind.Binding, token.Kind);
        Assert.AreEqual(name, token.Value);
        Assert.AreEqual(program.Length, token.End);
    }

    [TestMethod]
    public void Tokenize_DollarLoc_GivesLocation()
    {
        JqToken token = JqLexer.Tokenize("$__loc__").Tokens[0];

        Assert.AreEqual(JqTokenKind.Location, token.Kind);
        Assert.IsNull(token.Value);
    }

    [TestMethod]
    public void Tokenize_DollarThenSpace_GivesDollarAlone()
    {
        string kinds = KindsOf("$ x");

        Assert.AreEqual("Dollar Identifier", kinds);
    }

    [TestMethod]
    [DataRow("@base64", "base64")]
    [DataRow("@1_x", "1_x")]
    public void Tokenize_AtName_GivesFormatWithName(string program, string name)
    {
        JqToken token = JqLexer.Tokenize(program).Tokens[0];

        Assert.AreEqual(JqTokenKind.Format, token.Kind);
        Assert.AreEqual(name, token.Value);
    }

    [TestMethod]
    public void Tokenize_AtWithoutName_GivesInvalidCharacter()
    {
        string kinds = KindsOf("@ x");

        Assert.AreEqual("InvalidCharacter Identifier", kinds);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("123")]
    [DataRow("1.")]
    [DataRow("1.5")]
    [DataRow(".5")]
    [DataRow("1e3")]
    [DataRow("1E+3")]
    [DataRow("1.e-30")]
    [DataRow(".5e1")]
    public void Tokenize_Number_GivesOneNumberWithItsText(string program)
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize(program).Tokens;

        Assert.HasCount(2, tokens);
        Assert.AreEqual(JqTokenKind.Number, tokens[0].Kind);
        Assert.AreEqual(program, tokens[0].Value);
    }

    [TestMethod]
    [DataRow("1e", "Number Identifier")]
    [DataRow("1e+", "Number Identifier Plus")]
    [DataRow("1.e5 .5 1.", "Number Number Number")]
    [DataRow("1..2", "Number Number")]
    public void Tokenize_NumberWithoutExponentDigits_StopsBeforeExponent(string program, string expected)
    {
        string kinds = KindsOf(program);

        Assert.AreEqual(expected, kinds);
    }

    [TestMethod]
    public void Tokenize_String_GivesStartTextEnd()
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize("\"héllo world\"").Tokens;

        Assert.AreEqual("StringStart StringText StringEnd EndOfFile", string.Join(' ', tokens.Select(token => token.Kind)));
        Assert.AreEqual("héllo world", tokens[1].Value);
        Assert.AreEqual(1, tokens[1].Start);
        Assert.AreEqual(13, tokens[1].End);
    }

    [TestMethod]
    public void Tokenize_EmptyString_GivesStartAndEnd()
    {
        string kinds = KindsOf("\"\"");

        Assert.AreEqual("StringStart StringEnd", kinds);
    }

    [TestMethod]
    public void Tokenize_StringWithEscapes_SplitsTextAndEscapeRuns()
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize("\"a\\n\\t\\u00e9b\"").Tokens;

        Assert.AreEqual("a", tokens[1].Value);
        Assert.AreEqual("\\n\\t\\u00e9", tokens[2].Text);
        Assert.AreEqual("\n\té", tokens[2].Value);
        Assert.AreEqual("b", tokens[3].Value);
        Assert.AreEqual(JqTokenKind.StringEnd, tokens[4].Kind);
    }

    [TestMethod]
    public void Tokenize_EscapeRunStopsAtInterpolation_GivesEscapesThenInterpolation()
    {
        string kinds = KindsOf("\"\\n\\(1)\"");

        Assert.AreEqual("StringStart StringText InterpolationStart Number InterpolationEnd StringEnd", kinds);
    }

    [TestMethod]
    public void Tokenize_UnicodeEscapeTakesAtMostFourAlphanumerics_LeavesTheRestAsText()
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize("\"\\u0041BC\"").Tokens;

        Assert.AreEqual("A", tokens[1].Value);
        Assert.AreEqual("BC", tokens[2].Value);
    }

    [TestMethod]
    public void Tokenize_Interpolation_GivesInterpolationTokens()
    {
        string kinds = KindsOf("\"a\\(.b)c\"");

        Assert.AreEqual("StringStart StringText InterpolationStart Field InterpolationEnd StringText StringEnd", kinds);
    }

    [TestMethod]
    public void Tokenize_NestedInterpolation_ReturnsToEachEnclosingString()
    {
        string kinds = KindsOf("\"x\\(\"y\\((1))\")z\"");

        Assert.AreEqual(
            "StringStart StringText InterpolationStart StringStart StringText InterpolationStart LeftParenthesis Number"
            + " RightParenthesis InterpolationEnd StringEnd InterpolationEnd StringText StringEnd",
            kinds);
    }

    [TestMethod]
    public void Tokenize_FormatBeforeString_GivesFormatThenString()
    {
        string kinds = KindsOf("@base64 \"x\\(.)\"");

        Assert.AreEqual("Format StringStart StringText InterpolationStart Dot InterpolationEnd StringEnd", kinds);
    }

    [TestMethod]
    public void Tokenize_CommentToEndOfLine_IsSkipped()
    {
        string kinds = KindsOf("1 # two \r\n+ # three");

        Assert.AreEqual("Number Plus", kinds);
    }

    [TestMethod]
    public void Tokenize_CommentEndingInBackslashNewline_ContinuesOnTheNextLine()
    {
        string kinds = KindsOf("# c \\\n ~ \n1 # \\\r\n ~ \r\n2");

        Assert.AreEqual("Number Number", kinds);
    }

    [TestMethod]
    public void Tokenize_CommentWithDoubleBackslashBeforeNewline_EndsAtTheNewline()
    {
        string kinds = KindsOf("# a \\\\\n1");

        Assert.AreEqual("Number", kinds);
    }

    [TestMethod]
    [DataRow("# a \\")]
    [DataRow("# a \\\r b")]
    [DataRow("# a \r")]
    public void Tokenize_CommentToEndOfProgram_GivesNoTokens(string program)
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize(program).Tokens;

        Assert.ContainsSingle(tokens);
        Assert.AreEqual(JqTokenKind.EndOfFile, tokens[0].Kind);
    }

    [TestMethod]
    public void Tokenize_EmptyProgram_GivesEndOfFileAtZero()
    {
        JqToken token = JqLexer.Tokenize(string.Empty).Tokens.Single();

        Assert.AreEqual(new JqToken(JqTokenKind.EndOfFile, 0, 0, string.Empty, null, null), token);
    }

    [TestMethod]
    public void Tokenize_EndOfFile_CarriesTheLastTokensSpan()
    {
        JqToken token = JqLexer.Tokenize("1 + abc  ").Tokens[^1];

        Assert.AreEqual(new JqToken(JqTokenKind.EndOfFile, 4, 7, string.Empty, null, null), token);
    }

    [TestMethod]
    public void Tokenize_NonAsciiCharacter_GivesOneInvalidCharacterPerByte()
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize("é").Tokens;

        Assert.AreEqual(JqTokenKind.InvalidCharacter, tokens[0].Kind);
        Assert.AreEqual(1, tokens[1].Start);
        Assert.AreEqual(JqTokenKind.InvalidCharacter, tokens[1].Kind);
    }

    [TestMethod]
    [DataRow("~")]
    [DataRow("!")]
    [DataRow("`")]
    [DataRow("\f")]
    public void Tokenize_ByteNoRuleAccepts_GivesInvalidCharacter(string program)
    {
        string kinds = KindsOf(program);

        Assert.AreEqual("InvalidCharacter", kinds);
    }

    [TestMethod]
    public void Tokenize_BackslashAtEndOfString_GivesInvalidCharacter()
    {
        string kinds = KindsOf("\"abc\\");

        Assert.AreEqual("StringStart StringText InvalidCharacter", kinds);
    }

    [TestMethod]
    public void Tokenize_NullProgram_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqLexer.Tokenize(null!));
    }

    private static string KindsOf(string program)
    {
        IReadOnlyList<JqToken> tokens = JqLexer.Tokenize(program).Tokens;
        return string.Join(' ', tokens.Take(tokens.Count - 1).Select(token => token.Kind));
    }
}
