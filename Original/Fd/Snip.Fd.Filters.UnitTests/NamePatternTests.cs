using System.Text.RegularExpressions;
using Snip.Globset;
using Snip.RustRegex;

namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class NamePatternTests
{
    [TestMethod]
    [DataRow("main", "Main.RS", true)]
    [DataRow("Main", "Main.RS", true)]
    [DataRow("Main", "main.rs", false)]
    [DataRow("^lib\\.rs$", "lib.rs", true)]
    [DataRow("^lib\\.rs$", "xlib.rs", false)]
    [DataRow("zzz", "main.rs", false)]
    [DataRow("", "anything", true)]
    [DataRow("ABC|x", "x.rs", true)]
    [DataRow("(?i)abc", "ABC", true)]
    [DataRow("\\D", "ABC", true)]
    [DataRow("(?P<Name>abc)", "ABC", true)]
    public void IsMatch_RegexWithSmartCase_MatchesAnywhereInName(string pattern, string name, bool expected)
    {
        NamePattern namePattern = NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart);

        Assert.AreEqual(expected, namePattern.IsMatch(name));
        Assert.AreEqual(pattern, namePattern.Pattern);
    }

    [TestMethod]
    public void IsMatch_CaseSensitive_KeepsCaseOfLowercasePattern()
    {
        Assert.IsFalse(NamePattern.Create("main", PatternSyntax.Regex, CaseMode.Sensitive).IsMatch("Main.RS"));
    }

    [TestMethod]
    public void IsMatch_CaseInsensitive_IgnoresCaseOfUppercasePattern()
    {
        Assert.IsTrue(NamePattern.Create("MAIN", PatternSyntax.Regex, CaseMode.Insensitive).IsMatch("Main.RS"));
    }

    [TestMethod]
    [DataRow("*.rs", "Main.RS", true)]
    [DataRow("*.RS", "Main.RS", true)]
    [DataRow("*.RS", "main.rs", false)]
    [DataRow("main", "main.rs", false)]
    [DataRow("a*", "ABC", true)]
    [DataRow("A*", "a.d", false)]
    [DataRow("{a,x}.*", "x.rs", true)]
    public void IsMatch_Glob_MatchesWholeNameWithSmartCase(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Glob, CaseMode.Smart).IsMatch(name));
    }

    [TestMethod]
    public void Create_InvalidGlob_ThrowsGlobSyntaxException()
    {
        Assert.ThrowsExactly<GlobSyntaxException>(() => NamePattern.Create("[", PatternSyntax.Glob, CaseMode.Smart));
    }

    [TestMethod]
    [DataRow("a.b", "a.b", true)]
    [DataRow("a.b", "axb", false)]
    [DataRow("(", "x(y", true)]
    public void IsMatch_FixedString_MatchesLiteralText(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.FixedString, CaseMode.Smart).IsMatch(name));
    }

    [TestMethod]
    [DataRow("\\.+*?()|[]{}^$#&-~ \t\n/\"'<>,;:=!@%_`")]
    [DataRow("(?i)a # b")]
    [DataRow("a\\Eb\\Q")]
    public void IsMatch_FixedAndExactStrings_ReadNoCharacterAsSyntax(string text)
    {
        foreach (CaseMode mode in new[] { CaseMode.Sensitive, CaseMode.Insensitive })
        {
            Assert.IsTrue(NamePattern.Create(text, PatternSyntax.FixedString, mode).IsMatch($"x{text}y"), mode.ToString());
            Assert.IsFalse(NamePattern.Create(text, PatternSyntax.FixedString, mode).IsMatch("xaby"), mode.ToString());
            Assert.IsTrue(NamePattern.Create(text, PatternSyntax.Exact, mode).IsMatch(text), mode.ToString());
            Assert.IsFalse(NamePattern.Create(text, PatternSyntax.Exact, mode).IsMatch(text + "\n"), mode.ToString());
        }
    }

    // On Windows a name that is not valid Unicode holds half of a surrogate pair, as here.
    [TestMethod]
    public void IsMatch_FixedStringInANameThatIsNotValidUnicode_FindsTheTextAroundTheBadPart()
    {
        string name = "s\ud800Z.(x";

        Assert.IsTrue(NamePattern.Create("Z.(", PatternSyntax.FixedString, CaseMode.Smart).IsMatch(name));
        Assert.IsTrue(NamePattern.Create("z.(", PatternSyntax.FixedString, CaseMode.Smart).IsMatch(name));
        Assert.IsFalse(NamePattern.Create("sz", PatternSyntax.FixedString, CaseMode.Smart).IsMatch(name));
        Assert.IsFalse(NamePattern.Create("\uFFFD", PatternSyntax.FixedString, CaseMode.Smart).IsMatch(name));
    }

    [TestMethod]
    [DataRow("a.b", CaseMode.Smart, "A.B", true)]
    [DataRow("A.B", CaseMode.Smart, "a.b", false)]
    [DataRow("A.B", CaseMode.Insensitive, "a.b", true)]
    [DataRow("a.b", CaseMode.Sensitive, "a.b", true)]
    [DataRow("a.b", CaseMode.Smart, "xa.b", false)]
    [DataRow("a.b", CaseMode.Sensitive, "a.bx", false)]
    [DataRow("", CaseMode.Smart, "a", false)]
    [DataRow("", CaseMode.Sensitive, "", true)]
    public void IsMatch_ExactString_MatchesTheWholeName(string pattern, CaseMode mode, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Exact, mode).IsMatch(name));
    }

    // Measured with fd 10.5.2: \D is no capital in a regular expression, but the D of a fixed string is one, and so is a Roman numeral.
    [TestMethod]
    [DataRow("\\D", PatternSyntax.Regex, true)]
    [DataRow("\\D", PatternSyntax.FixedString, false)]
    [DataRow("[A]", PatternSyntax.Glob, false)]
    [DataRow("[a]", PatternSyntax.Glob, true)]
    [DataRow("\u2163", PatternSyntax.Regex, false)]
    [DataRow("\u24B6", PatternSyntax.Exact, false)]
    [DataRow("\U0001F130", PatternSyntax.Exact, false)]
    [DataRow("\U0001F150", PatternSyntax.Exact, false)]
    [DataRow("\U0001F170", PatternSyntax.Exact, false)]
    [DataRow("\U00010400", PatternSyntax.Exact, false)]
    [DataRow("\U0001F600", PatternSyntax.Exact, true)]
    public void CreateAll_SmartCase_LetsACapitalInOnePatternDecideForAll(string pattern, PatternSyntax syntax, bool ignoresCase)
    {
        IReadOnlyList<NamePattern> patterns = NamePattern.CreateAll(["b", pattern], syntax, CaseMode.Smart);

        Assert.HasCount(2, patterns);
        Assert.AreEqual(ignoresCase, patterns[0].IsMatch("B"));
    }

    [TestMethod]
    public void CreateAll_NoPatternOrOneEmptyOne_GivesNoneUnlessItIsExact()
    {
        Assert.IsEmpty(NamePattern.CreateAll([], PatternSyntax.Exact, CaseMode.Smart));
        Assert.IsEmpty(NamePattern.CreateAll([""], PatternSyntax.Glob, CaseMode.Smart));
        Assert.HasCount(1, NamePattern.CreateAll([""], PatternSyntax.Exact, CaseMode.Smart));
        Assert.HasCount(2, NamePattern.CreateAll(["", ""], PatternSyntax.Regex, CaseMode.Smart));
    }

    [TestMethod]
    public void CreateAll_SeveralInvalidPatterns_NamesTheFirst()
    {
        NamePatternException exception = Assert.ThrowsExactly<NamePatternException>(() => NamePattern.CreateAll(["a", "(", "["], PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual("(", exception.Pattern);
        Assert.IsInstanceOfType<RegexEngineException>(exception.InnerException);
        Assert.AreEqual(exception.InnerException.Message, exception.Message);
    }

    [TestMethod]
    [DataRow("**/sub/*", "/x/sub/b.rs", true)]
    [DataRow("*/b.rs", "/x/sub/b.rs", false)]
    [DataRow("**/su?/b.rs", "/x/sub/b.rs", true)]
    [DataRow("/x?sub/*", "/x/sub/b.rs", false)]
    public void IsMatch_GlobOnAPath_LetsOnlyTwoStarsCrossASeparator(string glob, string path, bool expected)
    {
        string native = path.Replace('/', Path.DirectorySeparatorChar);

        Assert.AreEqual(expected, NamePattern.Create(glob, PatternSyntax.Glob, CaseMode.Smart).IsMatch(native));
    }

    // Measured with fd 10.5.2 on Windows.
    [TestMethod]
    [DataRow(@"**\sub\*", true)]
    [DataRow(@"**/sub[/]b.rs", true)]
    [DataRow(@"**/sub[!x]b.rs", true)]
    [DataRow(@"**/sub[\]b.rs", false)]
    [DataRow(@"**\su[^]x]\*", true)]
    [DataRow(@"**\su[]x]\*", false)]
    [DataRow(@"**\su[!!]\*", true)]
    [DataRow(@"a\*", false)]
    public void IsMatch_GlobOnWindows_TakesABackslashForASeparatorButNotInAClass(string glob, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.CreateGlob(glob, ignoreCase: false, isWindows: true).IsMatch(@"Z:\x\sub\b.rs"));
    }

    [TestMethod]
    public void IsMatch_GlobElsewhere_TakesABackslashForAnEscape()
    {
        Assert.IsTrue(NamePattern.CreateGlob(@"a\*", ignoreCase: false, isWindows: false).IsMatch("a*"));
        Assert.IsFalse(NamePattern.CreateGlob(@"a\*", ignoreCase: false, isWindows: false).IsMatch("ab"));
        Assert.IsTrue(NamePattern.CreateGlob("a?b", ignoreCase: false, isWindows: false).IsMatch(@"a\b"));
    }

    [TestMethod]
    [DataRow(@"a\[")]
    [DataRow(@"a\[!")]
    [DataRow(@"a\[b\")]
    public void Create_AnUnclosedClassOnWindows_IsRefused(string glob)
    {
        GlobSyntaxException exception = Assert.ThrowsExactly<GlobSyntaxException>(() => NamePattern.CreateGlob(glob, ignoreCase: false, isWindows: true));

        Assert.AreEqual(GlobSyntaxError.UnclosedClass, exception.Error);
    }

    // Measured with the pinned fd 10.5.2 on Windows: a count too large for the non-backtracking engine still matches as fd does.
    [TestMethod]
    [DataRow("a{99999}", "a", false)]
    [DataRow("a{2}{3}", "aaaaaa", true)]
    [DataRow("[^a-z]+\\b-\\b{start}", "aa 12-x", true)]
    [DataRow("[^a-z]+\\b-x\\b{end}", "aa 12-x", true)]
    [DataRow("-+\\B-\\b{start}", "ab---cd", true)]
    [DataRow("[^a-z]+\\b-\\b{start}", "aa 12", false)]
    public void IsMatch_RegexCrateSyntax_MatchesAsFdDoes(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Sensitive).IsMatch(name));
    }

    // Measured with the pinned fd 10.5.2 on Windows; the translator's refusals are pinned in Snip.RustRegex.UnitTests.
    [TestMethod]
    public void Create_APatternTheRegexCrateRefuses_ThrowsItsReasonAndSpan()
    {
        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create("\\e", PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual("unrecognized escape sequence", exception.Reason);
        Assert.AreEqual(new Range(0, 2), exception.Spans[0]);
    }

    [TestMethod]
    [DataRow('(', ')')]
    [DataRow('[', ']')]
    public void Create_PartsInOneAnother_AreRefusedPast250(char open, char close)
    {
        Assert.IsTrue(NamePattern.Create(Nested(250), PatternSyntax.Regex, CaseMode.Smart).IsMatch("abc"));

        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create(Nested(251), PatternSyntax.Regex, CaseMode.Smart));
        Assert.AreEqual("exceed the maximum number of nested parentheses/brackets (250)", exception.Reason);
        Assert.AreEqual(250..253, exception.Spans[0]);

        Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create(Nested(100_000), PatternSyntax.Regex, CaseMode.Smart));

        string Nested(int depth) => new string(open, depth) + "a" + new string(close, depth);
    }

    [TestMethod]
    public void Create_FixedStringOfManyBrackets_MatchesItAsItIs()
    {
        string brackets = new('(', 300);

        Assert.IsTrue(NamePattern.Create(brackets, PatternSyntax.FixedString, CaseMode.Smart).IsMatch(brackets));
    }

    [TestMethod]
    [DataRow("(", RegexParseError.InsufficientClosingParentheses, 1)]
    [DataRow("(?P<a>x)(", RegexParseError.InsufficientClosingParentheses, 9)]
    [DataRow("\\x{41})", RegexParseError.InsufficientOpeningParentheses, 7)]
    [DataRow("\\pq", RegexParseError.UnrecognizedUnicodeProperty, 3)]
    [DataRow("[\\p{Foo}]", RegexParseError.UnrecognizedUnicodeProperty, 8)]
    [DataRow("\\p", RegexParseError.InvalidUnicodePropertyEscape, 2)]
    [DataRow("(?i", RegexParseError.InvalidGroupingConstruct, 3)]
    [DataRow("(?<", RegexParseError.InvalidGroupingConstruct, 3)]
    public void Create_ATranslationDotNetRefuses_ThrowsItsErrorAtThePatternOffset(string pattern, RegexParseError error, int offset)
    {
        RegexEngineException exception = Assert.ThrowsExactly<RegexEngineException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual(error, exception.ParseError);
        Assert.AreEqual(offset, exception.PatternOffset);
        Assert.IsInstanceOfType<RegexParseException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("[a&&b]")]
    [DataRow("[a--b]")]
    [DataRow("[a~~b]")]
    [DataRow("[a[^b[^c]]]")]
    [DataRow("[^[^a][^b]]")]
    public void Create_AClassSetOperationNotYetTranslated_ThrowsFormatException(string pattern)
    {
        FormatException exception = Assert.ThrowsExactly<FormatException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.IsInstanceOfType<NotSupportedException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("abc", false)]
    [DataRow("aBc", true)]
    [DataRow("\\D\\W", false)]
    [DataRow("\\p{Lu}x", false)]
    [DataRow("\\p{Lu", false)]
    [DataRow("\\P{Lu}X", true)]
    [DataRow("\\p", false)]
    [DataRow("(?<Name>x)", false)]
    [DataRow("(?P<Name>x)Y", true)]
    [DataRow("(?<Name", false)]
    [DataRow("(?:A)", true)]
    [DataRow("(?U:a)", false)]
    [DataRow("(?iUR)a(?-U", false)]
    [DataRow("(?U)A", true)]
    [DataRow("\\x{41}", true)]
    [DataRow("\\x41b", true)]
    [DataRow("\\xAB", false)]
    [DataRow("\\u00e9\\U0001D400", true)]
    [DataRow("\\x{zz}a", false)]
    [DataRow("\\x", false)]
    [DataRow("\\", false)]
    [DataRow("\u4e2d", false)]
    public void HasUppercaseLiteral_CountsOnlyLiteralUppercaseLetters(string pattern, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.HasUppercaseLiteral(pattern));
    }

    // Expected answers are fd 10.5.2's. .NET is wrong about the first two, and runs without end or out of memory on the last with its backtracking engine.
    [TestMethod]
    [Timeout(10_000, CooperativeCancellation = true)]
    [DataRow(@"(?:b+|){2,}\B", "aabb", true)]
    [DataRow(@"x(?:|(?:c*\b)+?){2}?a", "xa", true)]
    [DataRow(@"(?:b+|){2,}\B", "a", false)]
    [DataRow(@"(?:x|(?:\b|b?)*?x)zz|\b{start}zz", "xab---cd", false)]
    [DataRow(@"(?:x|(?:\b|b?)*?x)zz|\b{start}zz", "a zz", true)]
    public void IsMatch_RepetitionOfWhatCanMatchNoText_MatchesAsFdDoes(string pattern, string name, bool expected) =>
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart).IsMatch(name));

    [TestMethod]
    [Timeout(10_000, CooperativeCancellation = true)]
    public void IsMatch_WordStartAfterWhatWouldBacktrackWithoutEnd_AnswersInTime() =>
        Assert.IsFalse(NamePattern.Create(@"\b{start}(a|a)*c", PatternSyntax.Regex, CaseMode.Smart).IsMatch(new string('a', 200)));

    // Expected answers are fd 10.5.2's, whose case folding knows pairs that .NET's does not.
    [TestMethod]
    [DataRow("s", CaseMode.Smart, "b\u017F", true)]
    [DataRow("\u03C3", CaseMode.Smart, "d\u03C2", true)]
    [DataRow("\u00B5", CaseMode.Smart, "j\u03BC", true)]
    [DataRow("(?i)\u03A3", CaseMode.Smart, "d\u03C2", true)]
    [DataRow(@"(?i)^\w\p{Lu}$", CaseMode.Smart, "a\u0138", false)]
    [DataRow(@"(?i)^\w\p{Lu}$", CaseMode.Smart, "aA", true)]
    [DataRow("\u2170|s", CaseMode.Smart, "\u2160r", true)]
    [DataRow("\u2160|s", CaseMode.Smart, "\u2170t", false)]
    [DataRow("\U00010400", CaseMode.Insensitive, "v\U00010428", true)]
    [DataRow("\U00010428", CaseMode.Smart, "v\U00010400", true)]
    [DataRow("\U00010400", CaseMode.Smart, "v\U00010428", false)]
    [DataRow("\U00010428+$", CaseMode.Insensitive, "v\U00010400\U00010428", true)]
    [DataRow("(?-i)s", CaseMode.Insensitive, "b\u017F", false)]
    public void IsMatch_LetterWithMoreFormsThanDotNetKnows_FindsThemAllWhenCaseIsIgnored(string pattern, CaseMode mode, string name, bool expected) =>
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Regex, mode).IsMatch(name));
}
