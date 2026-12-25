using System.Text.RegularExpressions;
using Snip.RustRegex.Structure;

namespace Snip.RustRegex;

/// <summary>The word characters up to U+FFFF: rg 16.0.0's <c>\w</c> matches 50,811 of them, of which .NET's leaves out 392.</summary>
[TestClass]
public sealed class RustWordCharactersTests
{
    // Half a surrogate pair is no character.
    private static readonly string Basic = string.Concat(Enumerable.Range(0, char.MaxValue + 1).Select(code => (char)code).Where(character => !char.IsSurrogate(character)));

    [TestMethod]
    [DataRow("\\w", 50_811)]
    [DataRow("[\\w]", 50_811)]
    [DataRow("[^\\W]", 50_811)]
    [DataRow("[^\\W\\d_]", 50_440)]
    [DataRow("[\\w-[\\u0903]]", 50_810)]
    [DataRow("\\W", 12_677)]
    [DataRow("[\\W]", 12_677)]
    [DataRow("[^\\w]", 12_677)]
    [DataRow("[\\W\\u0903]", 12_678)]
    public void Extend_WordClass_MatchesAsManyCharactersAsRipgrep(string atom, int expected) =>
        Assert.HasCount(expected, Regex.Matches(Basic, RustWordCharacters.Extend(atom), RegexOptions.CultureInvariant));

    [TestMethod]
    public void Word_EveryCharacter_IsOneOfTheSetThatPatternsAreMeasuredBy()
    {
        CharacterSet words = UnicodeSets.Perl('w', isUnicode: true);

        Assert.AreEqual(string.Concat(Basic.Where(character => words.Contains(character))), Regex.Replace(Basic, RustWordCharacters.Extend("\\W"), string.Empty));
    }

    [TestMethod]
    [DataRow("\\d")]
    [DataRow("a")]
    [DataRow("\\b")]
    [DataRow("[\\\\w\\p{Lu}\\]]")]
    public void Extend_AnythingElse_StaysAsItIs(string atom) => Assert.AreEqual(atom, RustWordCharacters.Extend(atom));
}
