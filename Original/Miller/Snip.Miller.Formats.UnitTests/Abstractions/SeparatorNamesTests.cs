namespace Snip.Miller.Formats.Abstractions;

/// <summary>Expected separators measured with mlr 6.24.0: <c>mlr -n --ofs NAME put 'end{print "x" . OFS . "y"}'</c>.</summary>
[TestClass]
public sealed class SeparatorNamesTests
{
    [TestMethod]
    [DataRow("ascii_esc", "\u001b")]
    [DataRow("ascii_etx", "\u0003")]
    [DataRow("ascii_fs", "\u001c")]
    [DataRow("ascii_gs", "\u001d")]
    [DataRow("ascii_null", "\0")]
    [DataRow("ascii_rs", "\u001e")]
    [DataRow("ascii_soh", "\u0001")]
    [DataRow("ascii_stx", "\u0002")]
    [DataRow("ascii_us", "\u001f")]
    [DataRow("asv_fs", "\u001f")]
    [DataRow("asv_rs", "\u001e")]
    [DataRow("colon", ":")]
    [DataRow("comma", ",")]
    [DataRow("cr", "\r")]
    [DataRow("crcr", "\r\r")]
    [DataRow("crlf", "\r\n")]
    [DataRow("crlfcrlf", "\r\n\r\n")]
    [DataRow("equals", "=")]
    [DataRow("lf", "\n")]
    [DataRow("lflf", "\n\n")]
    [DataRow("newline", "\n")]
    [DataRow("pipe", "|")]
    [DataRow("semicolon", ";")]
    [DataRow("slash", "/")]
    [DataRow("space", " ")]
    [DataRow("tab", "\t")]
    [DataRow("usv_fs", "\u241f")]
    [DataRow("usv_rs", "\u241e")]
    public void Resolve_Name_GivesNamedSeparator(string argument, string expected)
    {
        string separator = SeparatorNames.Resolve(argument);

        Assert.AreEqual(expected, separator);
    }

    [TestMethod]
    [DataRow("spaces")]
    [DataRow("tabs")]
    [DataRow("whitespace")]
    [DataRow(";;")]
    [DataRow("a\"b")]
    public void Resolve_RegexNameOrPlainText_GivesArgumentAsItIs(string argument)
    {
        string separator = SeparatorNames.Resolve(argument);

        Assert.AreEqual(argument, separator);
    }

    [TestMethod]
    [DataRow(@"a\tb", "a\tb")]
    [DataRow(@"\n", "\n")]
    [DataRow(@"\r", "\r")]
    [DataRow(@"\\", "\\")]
    [DataRow(@"\""", "\"")]
    [DataRow(@"\a\b\f\v", "\a\b\f\v")]
    [DataRow(@"\x41", "A")]
    [DataRow(@"\u0041", "A")]
    [DataRow(@"\U00000041", "A")]
    [DataRow(@"\101", "A")]
    [DataRow(@"\400", "\0")]
    [DataRow(@"\u00e9", "\u00e9")]
    [DataRow(@"\q", @"\q")]
    [DataRow(@"\x4", @"\x4")]
    [DataRow(@"\x4g", @"\x4g")]
    [DataRow(@"\x", @"\x")]
    [DataRow(@"x\", @"x\")]
    [DataRow(@"\t\q", "\t\\q")]
    [DataRow(@"\x41\q", "A\\q")]
    [DataRow(@"\z\t", "\\z\t")]
    [DataRow("a\"\\t", "a\"\t")]
    [DataRow(@"\ud800", @"\ud800")]
    [DataRow(@"\U00110000", @"\U00110000")]
    [DataRow(@"\19", @"\19")]
    public void Resolve_Escapes_DecodesEachKnownEscape(string argument, string expected)
    {
        string separator = SeparatorNames.Resolve(argument);

        Assert.AreEqual(expected, separator);
    }

    [TestMethod]
    [DataRow("spaces", "( )+")]
    [DataRow("tabs", "(\t)+")]
    [DataRow("whitespace", "([ \t])+")]
    [DataRow("semicolon", "semicolon")]
    [DataRow(@"[,;]+", @"[,;]+")]
    public void ResolveRegex_Argument_GivesRegexNameOrArgument(string argument, string expected)
    {
        string pattern = SeparatorNames.ResolveRegex(argument);

        Assert.AreEqual(expected, pattern);
    }

    [TestMethod]
    public void WhitespaceRegex_Always_IsRunsOfSpacesAndTabs()
    {
        Assert.AreEqual("([ \t])+", SeparatorNames.WhitespaceRegex);
    }

    [TestMethod]
    public void Resolve_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SeparatorNames.Resolve(null!));
    }

    [TestMethod]
    public void ResolveRegex_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SeparatorNames.ResolveRegex(null!));
    }
}
