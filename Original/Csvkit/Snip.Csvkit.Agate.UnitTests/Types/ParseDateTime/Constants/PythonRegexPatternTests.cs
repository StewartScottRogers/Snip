using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

/// <summary>Pins the translation of CPython 3.14 <c>re</c> patterns on <c>str</c> to .NET, and <c>re.escape</c>.</summary>
[TestClass]
public sealed class PythonRegexPatternTests
{
    /// <summary>CPython 3.14 <c>re.escape</c> backslashes <c>_special_chars_map</c> (with <c>-</c>, <c>.</c> and space) but not <c>:</c> or <c>/</c>.</summary>
    [TestMethod]
    public void Escape_SpecialCharacters_AreBackslashedOthersKept()
    {
        Assert.AreEqual(@"a\.b\-c:d/\ e\|f", PythonRegexPattern.Escape("a.b-c:d/ e|f"));
    }

    /// <summary>Named groups, back references and conditionals take .NET's syntax; unnamed groups are named by their Python number.</summary>
    [TestMethod]
    public void ToDotNet_Groups_TakeDotNetSyntaxAndPythonNumbers()
    {
        Assert.AreEqual(@"(?<g1>a)(?<x>b)(?:c)\k<x>(?(x)y|z)(?=d)", PythonRegexPattern.ToDotNet("(a)(?P<x>b)(?:c)(?P=x)(?(x)y|z)(?=d)"));

        Match match = new Regex(PythonRegexPattern.ToDotNet("(a)(?P<x>b)(c)")).Match("abc");

        Assert.AreEqual("a", match.Groups[1].Value);
        Assert.AreEqual("b", match.Groups[2].Value);
        Assert.AreEqual("c", match.Groups[3].Value);
    }

    /// <summary>Character classes keep a leading <c>]</c> literal and their escapes; <c>\s</c> and <c>\w</c> in them take Python's members.</summary>
    [TestMethod]
    public void ToDotNet_CharacterClasses_KeepLiteralBracketAndTranslateEscapes()
    {
        Assert.AreEqual(@"[^\]a][\]b][\s\x1c-\x1f(\[][\p{L}\p{Nd}\p{Nl}\p{No}_][\d]\d", PythonRegexPattern.ToDotNet(@"[^]a][]b][\s(\[][\w][\d]\d"));
    }

    /// <summary>Python's <c>\s</c> on <c>str</c> is <c>str.isspace()</c>, which takes U+001C to U+001F as .NET's <c>\s</c> does not.</summary>
    [TestMethod]
    public void ToDotNet_Whitespace_MatchesPythonsIsSpace()
    {
        Regex space = new("^" + PythonRegexPattern.ToDotNet(@"\s") + "$");
        Regex nonSpace = new("^" + PythonRegexPattern.ToDotNet(@"\S") + "$");

        Assert.IsTrue(space.IsMatch("\u001c"));
        Assert.IsTrue(space.IsMatch("\u3000"));
        Assert.IsFalse(space.IsMatch("x"));
        Assert.IsTrue(nonSpace.IsMatch("x"));
        Assert.IsFalse(nonSpace.IsMatch("\u001f"));
    }

    /// <summary>Python's <c>\w</c> on <c>str</c> is <c>str.isalnum()</c> or <c>_</c>: letter numbers count, combining marks and <c>‿</c> do not; <c>\b</c> and <c>\B</c> follow it.</summary>
    [TestMethod]
    public void ToDotNet_WordCharactersAndBoundaries_FollowPythonsIsAlnum()
    {
        Regex word = new("^" + PythonRegexPattern.ToDotNet(@"\w") + "$");
        Regex nonWord = new("^" + PythonRegexPattern.ToDotNet(@"\W") + "$");

        Assert.IsTrue(word.IsMatch("\u216b"));
        Assert.IsTrue(word.IsMatch("_"));
        Assert.IsFalse(word.IsMatch("\u0301"));
        Assert.IsFalse(word.IsMatch("\u203f"));
        Assert.IsTrue(nonWord.IsMatch("\u0301"));
        Assert.IsTrue(new Regex(PythonRegexPattern.ToDotNet(@"e\b")).IsMatch("e\u0301"));
        Assert.IsFalse(new Regex(PythonRegexPattern.ToDotNet(@"e\B")).IsMatch("e\u0301"));
        Assert.IsTrue(new Regex(PythonRegexPattern.ToDotNet(@"e\B")).IsMatch("ex"));
    }

    /// <summary>Python's <c>\d</c> on <c>str</c> is Unicode's decimal digits, as .NET's is: <c>٣</c> (U+0663) matches, <c>²</c> does not.</summary>
    [TestMethod]
    public void ToDotNet_Digits_MatchUnicodeDecimalDigits()
    {
        Regex digit = new("^" + PythonRegexPattern.ToDotNet(@"\d") + "$");

        Assert.IsTrue(digit.IsMatch("\u0663"));
        Assert.IsFalse(digit.IsMatch("\u00b2"));
    }
}
