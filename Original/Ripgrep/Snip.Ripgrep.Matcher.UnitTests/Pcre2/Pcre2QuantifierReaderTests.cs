namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2QuantifierReaderTests
{
    [TestMethod]
    [DataRow("", "a*", "aaa a{2 a{,} a{x}", "<aaa><a><><><a><><><><a><><><>")]
    [DataRow("", "a+", "aaa a{2 a{,} a{x}", "<aaa><a><a><a>")]
    [DataRow("", "a?", "aaa a{2 a{,} a{x}", "<a><a><a><a><><><a><><><><a><><><>")]
    [DataRow("", "a{2}", "aaa a{2 a{,} a{x}", "<aa>")]
    [DataRow("", "a{2,}", "aaa a{2 a{,} a{x}", "<aaa>")]
    [DataRow("", "a{1,2}", "aaa a{2 a{,} a{x}", "<aa><a><a><a><a>")]
    [DataRow("", "a{,2}", "aaa a{2 a{,} a{x}", "<aa><a><a><><><a><><><><a><><><>")]
    [DataRow("", "a{ 1 , 2 }", "aaa a{2 a{,} a{x}", "<aa><a><a><a><a>")]
    [DataRow("", "a{ 2 }", "aaa a{2 a{,} a{x}", "<aa>")]
    [DataRow("", "a{2", "aaa a{2 a{,} a{x}", "<a{2>")]
    [DataRow("", "a{,}", "aaa a{2 a{,} a{x}", "<a{,}>")]
    [DataRow("", "a{x}", "aaa a{2 a{,} a{x}", "<a{x}>")]
    [DataRow("", "a{}", "aaa a{2 a{,} a{x}", "")]
    [DataRow("", "a{2,x}", "aaa a{2 a{,} a{x}", "")]
    [DataRow("", "a*?", "aaa a{2 a{,} a{x}", "<><><><><><><><><><><><><><><><><><>")]
    [DataRow("", "a+?", "aaa a{2 a{,} a{x}", "<a><a><a><a><a><a>")]
    [DataRow("", "a??", "aaa a{2 a{,} a{x}", "<><><><><><><><><><><><><><><><><><>")]
    [DataRow("", "a*+a", "aaa a{2 a{,} a{x}", "")]
    [DataRow("", "a++a", "aaa a{2 a{,} a{x}", "")]
    [DataRow("", "a?+a", "aaa a{2 a{,} a{x}", "<aa>")]
    [DataRow("", "a{1,2}+a", "aaa a{2 a{,} a{x}", "<aaa>")]
    [DataRow("", "a{1,2}?", "aaa a{2 a{,} a{x}", "<a><a><a><a><a><a>")]
    [DataRow("", "{2", "aaa a{2 a{,} a{x}", "<{2>")]
    [DataRow("", "x{0}a", "aaa a{2 a{,} a{x}", "<a><a><a><a><a><a>")]
    [DataRow("", "a{0}", "aaa a{2 a{,} a{x}", "<><><><><><><><><><><><><><><><><><>")]
    [DataRow("", "(?:a){2}", "aaa a{2 a{,} a{x}", "<aa>")]
    [DataRow("", "a{1 }", "aaa a{2 a{,} a{x}", "<a><a><a><a><a><a>")]
    [DataRow("", "a{0065535,}", "aaa a{2 a{,} a{x}", "")]
    public void Read_Quantifier_RepeatsAsInRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "*", "a", "!3: quantifier does not follow a repeatable item")]
    [DataRow("", "+", "a", "!3: quantifier does not follow a repeatable item")]
    [DataRow("", "?", "a", "!3: quantifier does not follow a repeatable item")]
    [DataRow("", "{2}", "a", "!5: quantifier does not follow a repeatable item")]
    [DataRow("", "a**", "a", "!5: quantifier does not follow a repeatable item")]
    [DataRow("", "a{2}{3}", "a", "!9: quantifier does not follow a repeatable item")]
    [DataRow("", "a{2,1}", "a", "!8: numbers out of order in {} quantifier")]
    [DataRow("", "a{65536}", "a", "!10: number too big in {} quantifier")]
    [DataRow("", "a{1,65536}", "a", "!12: number too big in {} quantifier")]
    [DataRow("", "a{99999999999}", "a", "!16: number too big in {} quantifier")]
    [DataRow("", "^*", "a", "!4: quantifier does not follow a repeatable item")]
    [DataRow("", "\\b+", "a", "!5: quantifier does not follow a repeatable item")]
    [DataRow("", "(*)", "a", "!4: quantifier does not follow a repeatable item")]
    [DataRow("", "|*", "a", "!4: quantifier does not follow a repeatable item")]
    [DataRow("", "(?i)*", "a", "!7: quantifier does not follow a repeatable item")]
    [DataRow("", "\u00E9a{2,1}", "a", "!10: numbers out of order in {} quantifier")]
    [DataRow("", "a*{2}", "a", "!7: quantifier does not follow a repeatable item")]
    [DataRow("", "(?=a)|+", "a", "!9: quantifier does not follow a repeatable item")]
    public void Read_Fault_IsAtRgsOffset(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "a{\t1\t,\t2\t}", "aaa a", "<aa><a><a>")]
    [DataRow("", "(a){1,1}", "aaa a", "<a><a><a><a>")]
    public void Read_WithBlanksThatAreTabs_RepeatsAsInRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
