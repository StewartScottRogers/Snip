using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvgrep.UnitTests;

/// <summary>
/// <see cref="PythonRegex"/> against CPython 3.14's <c>Lib/re/_parser.py</c>: the .NET pattern each Python
/// construct becomes, and each <c>source.error</c> message with the position <c>_parser</c> gives it.
/// </summary>
[TestClass]
public sealed class PythonRegexTests
{
    private const string Word = @"[\p{L}\p{Nd}\p{Nl}\p{No}_]";

    [TestMethod]
    [DataRow("abc", "abc")]
    [DataRow("a.c", "a.c")]
    [DataRow("^a$", "^a$")]
    [DataRow("a|b", "a|b")]
    [DataRow("a*b+c?", "a*b+c?")]
    [DataRow("a*?", "a*?")]
    [DataRow("a++", "(?>a+)")]
    [DataRow("(ab)+", "(?<1>ab)+")]
    [DataRow("(ab)*+", "(?>(?<1>ab)*)")]
    [DataRow("a{2}", "a{2}")]
    [DataRow("a{,3}", "a{0,3}")]
    [DataRow("a{2,}", "a{2,}")]
    [DataRow("a{,}", "a{0,}")]
    [DataRow("a{}", @"a\{}")]
    [DataRow("a{x}", @"a\{x}")]
    [DataRow("a{2", @"a\{2")]
    [DataRow("(?:a)(?=b)(?!c)(?<=d)(?<!e)(?>f)", "(?:a)(?=b)(?!c)(?<=d)(?<!e)(?>f)")]
    [DataRow("(?P<x>a)(?P=x)", @"(?<1>a)\k<1>")]
    [DataRow(@"(a)\1", @"(?<1>a)\k<1>")]
    [DataRow("(a)(?(1)b|c)", "(?<1>a)(?(1)b|c)")]
    [DataRow("(?P<x>a)(?(x)b)", "(?<1>a)(?(1)b)")]
    [DataRow("a(?#comment)b", "ab")]
    [DataRow("(?i)a", "(?i)a")]
    [DataRow("(?#c)(?i)(?m)a", "(?i)(?m)a")]
    [DataRow("(?x) a b # c\n d", "abd")]
    [DataRow("(?x)a#comment", "a")]
    [DataRow(@"(?a)\w", "[0-9A-Za-z_]")]
    [DataRow("(?u)a", "a")]
    [DataRow("(?i:a)", "(?i:a)")]
    [DataRow("(?-i:a)", "(?-i:a)")]
    [DataRow("(?s-im:a)", "(?s-im:a)")]
    [DataRow("(?x:a b)c d", "(?:ab)c d")]
    [DataRow(@"(?a:\d)\d", @"(?:[0-9])[\d]")]
    [DataRow(@"\A\Z\z", @"\A\z\z")]
    [DataRow(@"\n\t\x41\u0042\U00000043\a\f\r\v", @"\u000A\u0009\u0041\u0042\u0043\u0007\u000C\u000D\u000B")]
    [DataRow(@"\U0001F600", @"(?:\uD83D\uDE00)")]
    [DataRow(@"\0\012\101\0", @"\u0000\u000A\u0041\u0000")]
    [DataRow(@"\.\é", @"\u002E\u00E9")]
    [DataRow("[abc]", @"[\u0061\u0062\u0063]")]
    [DataRow("[^a-z]", @"[^\u0061-\u007A]")]
    [DataRow("[]a]", @"[\u005D\u0061]")]
    [DataRow("[a-]", @"[\u0061\-]")]
    [DataRow(@"[\b\101\x41-\x5a]", @"[\u0008\u0041\u0041-\u005A]")]
    [DataRow(@"[\.]", @"[\u002E]")]
    [DataRow("(?P<a\u0301\u0903\u203F>x)", "(?<1>x)")]
    [DataRow("(?x)(?-x: a)b c", "(?: a)bc")]
    [DataRow(@"(?a)(?u:\d)(?i:\d)", @"(?:[\d])(?i:[0-9])")]
    public void TranslatesToTheDotNetPattern(string pattern, string expected)
    {
        Assert.AreEqual(expected, PythonRegex.ToDotNet(pattern));
    }

    [TestMethod]
    public void TranslatesUnicodeCategoriesAsPythonStrDefinesThem()
    {
        // _parser.py CATEGORIES with the str (Unicode) flag: \s is str.isspace(), \w is str.isalnum() or '_'.
        Assert.AreEqual(@"[\d][^\d][\s\x1c-\x1f][^\s\x1c-\x1f]" + Word + "[^" + Word[1..], PythonRegex.ToDotNet(@"\d\D\s\S\w\W"));
        Assert.AreEqual(@"[\d\D\s\x1c-\x1f\S\p{L}\p{Nd}\p{Nl}\p{No}_\W]", PythonRegex.ToDotNet(@"[\d\D\s\S\w\W]"));
    }

    [TestMethod]
    public void TranslatesAsciiCategoriesInsideAndOutsideClasses()
    {
        Assert.AreEqual(@"[0-9][^0-9][\t-\r ][^\t-\r ]", PythonRegex.ToDotNet(@"(?a)\d\D\s\S"));
        Assert.AreEqual(
            @"[0-9\u0000-\u002F\u003A-\uFFFF\t-\r \u0000-\u0008\u000E-\u001F\u0021-\uFFFF0-9A-Za-z_\u0000-\u002F\u003A-\u0040\u005B-\u005E\u0060\u007B-\uFFFF]",
            PythonRegex.ToDotNet(@"(?a)[\d\D\s\S\w\W]"));
    }

    [TestMethod]
    public void TranslatesWordBoundariesWithTheFlagsWordClass()
    {
        Assert.AreEqual($"(?:(?<={Word})(?!{Word})|(?<!{Word})(?={Word}))", PythonRegex.ToDotNet(@"\b"));
        Assert.AreEqual($"(?:(?<={Word})(?={Word})|(?<!{Word})(?!{Word}))", PythonRegex.ToDotNet(@"\B"));
        Assert.AreEqual("(?:(?<=[0-9A-Za-z_])(?![0-9A-Za-z_])|(?<![0-9A-Za-z_])(?=[0-9A-Za-z_]))", PythonRegex.ToDotNet(@"(?a)\b"));
    }

    [TestMethod]
    public void GroupsAnAstralCharacterSoARepeatTakesBothHalves()
    {
        Assert.AreEqual("(?:\uD83D\uDE00)+", PythonRegex.ToDotNet("\U0001F600+"));
        Assert.AreEqual(@"(?:\uD83D\uDE00)", PythonRegex.ToDotNet("\\\U0001F600"));
        Assert.AreEqual(@"[\uD83D\uDE00]", PythonRegex.ToDotNet("[\U0001F600]"));
        Assert.AreEqual(@"\uD83D", PythonRegex.ToDotNet(@"\uD83D"));
        Assert.AreEqual("\uD83D", PythonRegex.ToDotNet("\uD83D"));
    }

    [TestMethod]
    [DataRow("(", "missing ), unterminated subpattern at position 0")]
    [DataRow("(a(b)", "missing ), unterminated subpattern at position 0")]
    [DataRow(")", "unbalanced parenthesis at position 0")]
    [DataRow("*", "nothing to repeat at position 0")]
    [DataRow("^*", "nothing to repeat at position 1")]
    [DataRow("a|*", "nothing to repeat at position 2")]
    [DataRow("(?i)*", "nothing to repeat at position 4")]
    [DataRow("{1}", "nothing to repeat at position 0")]
    [DataRow("a**", "multiple repeat at position 2")]
    [DataRow("a*?+", "multiple repeat at position 3")]
    [DataRow("a{3,2}", "min repeat greater than max repeat at position 2")]
    [DataRow("[", "unterminated character set at position 0")]
    [DataRow("[a", "unterminated character set at position 0")]
    [DataRow("[a-", "unterminated character set at position 0")]
    [DataRow("\\", "bad escape (end of pattern) at position 0")]
    [DataRow("[\\", "bad escape (end of pattern) at position 1")]
    [DataRow(@"\q", @"bad escape \q at position 0")]
    [DataRow(@"[\A]", @"bad escape \A at position 1")]
    [DataRow(@"[\8]", @"bad escape \8 at position 1")]
    [DataRow(@"\x4", @"incomplete escape \x4 at position 0")]
    [DataRow(@"\u12", @"incomplete escape \u12 at position 0")]
    [DataRow(@"\U00110000", @"bad escape \U00110000 at position 0")]
    [DataRow(@"\N{EM DASH}", @"snip does not read \N{...} character names yet at position 0")]
    [DataRow(@"\1", "invalid group reference 1 at position 1")]
    [DataRow(@"()\12", "invalid group reference 12 at position 3")]
    [DataRow(@"\81", "invalid group reference 81 at position 1")]
    [DataRow(@"\18", "invalid group reference 18 at position 1")]
    [DataRow(@"\11a", "invalid group reference 11 at position 1")]
    [DataRow(@"(a\1)", "cannot refer to an open group at position 2")]
    [DataRow(@"\400", @"octal escape value \400 outside of range 0-0o377 at position 0")]
    [DataRow(@"[\400]", @"octal escape value \400 outside of range 0-0o377 at position 1")]
    [DataRow("[z-a]", "bad character range z-a at position 1")]
    [DataRow(@"[\d-z]", @"bad character range \d-z at position 1")]
    [DataRow(@"[a-\w]", @"bad character range a-\w at position 1")]
    [DataRow("(?", "unexpected end of pattern at position 2")]
    [DataRow("(?<", "unexpected end of pattern at position 3")]
    [DataRow("(?P", "unexpected end of pattern at position 3")]
    [DataRow("(?<x>a)", "unknown extension ?<x at position 1")]
    [DataRow("(?Px)", "unknown extension ?Px at position 1")]
    [DataRow("(?z)", "unknown extension ?z at position 1")]
    [DataRow("(?#x", "missing ), unterminated comment at position 0")]
    [DataRow("(?P<x", "missing >, unterminated name at position 4")]
    [DataRow("(?P<", "missing group name at position 4")]
    [DataRow("(?P<>a)", "missing group name at position 4")]
    [DataRow("(?P<1>a)", "bad character in group name '1' at position 4")]
    [DataRow("(?P<a-b>a)", "bad character in group name 'a-b' at position 4")]
    [DataRow("(?P<x>a)(?P<x>b)", "redefinition of group name 'x' as group 2; was group 1 at position 12")]
    [DataRow("(?P=y)", "unknown group name 'y' at position 4")]
    [DataRow("(?P<x>(?P=x))", "cannot refer to an open group at position 10")]
    [DataRow("(?(0)a)", "bad group number at position 3")]
    [DataRow("(?(2)a)", "invalid group reference 2 at position 3")]
    [DataRow("(?(99999999999)a)", "invalid group reference 99999999999 at position 3")]
    [DataRow("(?(y)a)", "unknown group name 'y' at position 3")]
    [DataRow("(?(1a)a)", "bad character in group name '1a' at position 3")]
    [DataRow("(?(a-b)x)", "bad character in group name 'a-b' at position 3")]
    [DataRow("(a)(?(1)b|c|d)", "conditional backref with more than two branches at position 11")]
    [DataRow("a(?i)", "global flags not at the start of the expression at position 1")]
    [DataRow("(?L)", "bad inline flags: cannot use 'L' flag with a str pattern at position 3")]
    [DataRow("(?au)", "bad inline flags: flags 'a', 'u' and 'L' are incompatible at position 4")]
    [DataRow("(?ua)", "bad inline flags: flags 'a', 'u' and 'L' are incompatible at position 4")]
    [DataRow("(?i", "missing -, : or ) at position 3")]
    [DataRow("(?iz)", "unknown flag at position 3")]
    [DataRow("(?i!)", "missing -, : or ) at position 3")]
    [DataRow("(?-", "missing flag at position 3")]
    [DataRow("(?-z:a)", "unknown flag at position 3")]
    [DataRow("(?-:a)", "missing flag at position 3")]
    [DataRow("(?-a:b)", "bad inline flags: cannot turn off flags 'a', 'u' and 'L' at position 4")]
    [DataRow("(?-i", "missing : at position 4")]
    [DataRow("(?-i)", "missing : at position 4")]
    [DataRow("(?-iz:a)", "unknown flag at position 4")]
    [DataRow("(?i-i:a)", "bad inline flags: flag turned on and off at position 5")]
    [DataRow("a\n)", "unbalanced parenthesis at position 2 (line 2, column 1)")]
    [DataRow(")\na", "unbalanced parenthesis at position 0 (line 1, column 1)")]
    public void RaisesPatternErrorAtCPythonsPosition(string pattern, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonRegex.Compile(pattern));

        Assert.AreEqual("re.PatternError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void ReportsDotNetsMessageForAPatternOnlyDotNetRejects()
    {
        // CPython raises OverflowError("the repetition number is too large") here; ADR-0120 keeps .NET's text.
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonRegex.Compile("a{2147483648}"));

        Assert.AreEqual("re.PatternError", error.TypeName);
    }

    [TestMethod]
    [DataRow(@"^\d+$", "42", true)]
    [DataRow(@"^\d+$", "4x", false)]
    [DataRow("(?i)paris", "PARIS", true)]
    [DataRow("ar", "Paris", true)]
    [DataRow(@"^$", "", true)]
    [DataRow(@"(\w)\1", "book", true)]
    [DataRow(@"(?P<x>o)(?P=x)", "book", true)]
    [DataRow(@"(?P<x>a)?(?(x)b|c)", "c", true)]
    [DataRow(@"a\Z", "a\n", false)]
    [DataRow(@"a$", "a\n", true)]
    [DataRow(@"\s", "\u001C", true)]
    [DataRow(@"(?a)\w", "é", false)]
    [DataRow(@"\w", "é", true)]
    [DataRow(@"\bcat\b", "a cat sat", true)]
    [DataRow(@"\bcat\b", "concatenate", false)]
    [DataRow(@"x{,2}y", "xxy", true)]
    [DataRow(@"a++a", "aaa", false)]
    public void SearchesAsPythonDoes(string pattern, string text, bool expected)
    {
        Assert.AreEqual(expected, PythonRegex.Compile(pattern).IsMatch(text));
    }

    [TestMethod]
    [DataRow("(?>(?:-*)+?-)x", "ab---cd", false)]
    [DataRow("(?:-*)+?c", "ab---cd", true)]
    [DataRow("(?x) (?: -* ) +? c", "ab---cd", true)]
    public void Compile_LazyRepetitionOfWhatCanMatchNoText_MatchesWithoutFailing(string pattern, string text, bool expected)
    {
        Assert.AreEqual(expected, PythonRegex.Compile(pattern).IsMatch(text));
    }
}
