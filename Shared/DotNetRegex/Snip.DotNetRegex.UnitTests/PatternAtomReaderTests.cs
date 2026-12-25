using System.Text.RegularExpressions;

namespace Snip.DotNetRegex;

[TestClass]
public sealed class PatternAtomReaderTests
{
    [TestMethod]
    [DataRow("ab+", "a b")]
    [DataRow("\\w[a-z]?\\u0041{2,3}|.", "\\w [a-z] \\u0041 .")]
    [DataRow("^a$|\\Ab\\z", "^ a $ \\A b \\z")]
    [DataRow("[]a][^]-][\\s\\S-[a\\]]]", "[]a] [^]-] [\\s\\S-[a\\]]]")]
    [DataRow("(a)(?:b)(?<n>c)(?>d)(?=e)(?!f)(?<=g)(?<!h)", "a b c d e f g h")]
    [DataRow("(?(1)a|b)(?:\\k<1>)\\12\\cA\\p{Lu}", "1 a b \\k<1> \\12 \\cA \\p{Lu}")]
    [DataRow("(?x) a #b c\n d", "a d")]
    [DataRow("(?x)a#b", "a")]
    [DataRow("(?x:a b)c d", "a b c   d")]
    [DataRow("(?x)a(?-x) #", "a   #")]
    public void ReadTokens_Expression_GivesItsAtomsAndAllOfItsText(string expression, string atoms)
    {
        List<PatternToken> tokens = [.. PatternAtomReader.ReadTokens(expression, RegexOptions.None)];

        Assert.AreEqual(expression, string.Concat(tokens.Select(token => token.Text)));
        Assert.AreEqual(atoms, string.Join(' ', tokens.Where(token => token.Atom is not null).Select(token => token.Text)));
    }

    [TestMethod]
    [DataRow("(?i)a", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    [DataRow("(?im-s)a", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    [DataRow("(?i:b)a", RegexOptions.Singleline)]
    [DataRow("(?-s:a", RegexOptions.None)]
    public void ReadTokens_Options_AreThoseInForce(string expression, RegexOptions expected) =>
        Assert.AreEqual(expected, PatternAtomReader.ReadTokens(expression, RegexOptions.Singleline).Last().Options);

    [TestMethod]
    [DataRow("^", true, false)]
    [DataRow("(?-m)^", true, true)]
    [DataRow("\\A", true, true)]
    [DataRow("a", false, false)]
    public void Read_Anchor_TellsWhetherItIsOneOfTheWholeText(string expression, bool isAnchor, bool isWholeText)
    {
        PatternAtom atom = PatternAtomReader.Read(expression, isDotAll: false).Single();

        Assert.AreEqual((isAnchor, isWholeText), (atom.IsAnchor, atom.IsWholeTextAnchor));
    }

    [TestMethod]
    public void Read_SameAtomTwice_GivesItOnce() => Assert.HasCount(1, PatternAtomReader.Read("a+a", isDotAll: true));

    [TestMethod]
    [DataRow("a", "ba", true)]
    [DataRow("a", "b", false)]
    [DataRow(".", "\n", false)]
    [DataRow("(?s).", "\n", true)]
    [DataRow("[^a]", "a\n", true)]
    [DataRow("\\B", "a", false)]
    public void MatchesOneOf_Characters_TellsWhetherTheAtomMatchesOne(string expression, string characters, bool expected) =>
        Assert.AreEqual(expected, PatternAtomReader.Read(expression, isDotAll: false).Single().MatchesOneOf(characters));
}
