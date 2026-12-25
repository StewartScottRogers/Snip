using System.Text;

namespace Snip.Miller;

[TestClass]
public sealed class GoFileNamePatternTests
{
    [TestMethod]
    [DataRow("a.csv", "a.csv", true)]
    [DataRow("a.csv", "a.csv2", false)]
    [DataRow("a.csv", "a", false)]
    [DataRow("*.csv", "a.csv", true)]
    [DataRow("*.csv", ".csv", true)]
    [DataRow("*.csv", "a.csv.csv", true)]
    [DataRow("*.csv", "A.CSV", false)]
    [DataRow("*", "", true)]
    [DataRow("a**", "a", true)]
    [DataRow("a*b*c", "aXbYc", true)]
    [DataRow("a*b*c", "aXbY", false)]
    [DataRow("?", "é", true)]
    [DataRow("?", "ab", false)]
    [DataRow("?", "", false)]
    [DataRow("[a-c]x", "bx", true)]
    [DataRow("[a-c]x", "dx", false)]
    [DataRow("[^a-c]x", "dx", true)]
    [DataRow("[^a-c]", "", false)]
    [DataRow("[ab]", "b", true)]
    [DataRow("[à-ü]", "é", true)]
    [DataRow("[*]a", "*a", true)]
    [DataRow("[[]a", "[a", true)]
    [DataRow("", "", true)]
    [DataRow("", "a", false)]
    public void Matches_WellFormedPattern_TellsWhetherTheWholeNameMatches(string pattern, string name, bool expected) =>
        Assert.AreEqual(expected, Matches(pattern, name));

    [TestMethod]
    [DataRow("[a", "")]
    [DataRow("[", "a")]
    [DataRow("[]a]", "a")]
    [DataRow("[-a]", "a")]
    [DataRow("[a-]", "a")]
    [DataRow("[a-", "a")]
    [DataRow("*[a", "x")]
    public void Matches_MalformedClass_GivesNull(string pattern, string name) => Assert.IsNull(Matches(pattern, name));

    [TestMethod]
    public void Matches_MalformedClassAfterAPartThatFails_IsNotSeen()
    {
        Assert.IsFalse(Matches("a*[b", "x"));
        Assert.IsNull(Matches("a*[b", "ax"));
    }

    [TestMethod]
    public void Matches_StarBeforeQuestionMarks_MayEndInsideACharacter()
    {
        // Measured: mlr 6.24.0 expands *??.tsv to 日.tsv, and ??.tsv not.
        Assert.IsTrue(Matches("*??", "日"));
        Assert.IsFalse(Matches("??", "日"));
    }

    private static bool? Matches(string pattern, string name) => GoFileNamePattern.Matches(Encoding.UTF8.GetBytes(pattern), Encoding.UTF8.GetBytes(name));
}
