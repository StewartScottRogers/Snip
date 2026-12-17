using Snip.Eza.Render.Colours.Environment;

namespace Snip.Eza.Render.UnitTests.Colours.Environment;

[TestClass]
public sealed class NameGlobTests
{
    // Measured on eza 0.23.5 with EZA_COLORS="<pattern>=35" over files .hid, [a, a.txt, b.rs, zz and the like.
    [TestMethod]
    [DataRow("*.txt", "a.txt", true)]
    [DataRow("*.txt", "c.TXT", false)]
    [DataRow("*.TXT", "a.txt", false)]
    [DataRow("A.txt", "a.txt", false)]
    [DataRow("*", ".hid", true)]
    [DataRow(".*", ".hid", true)]
    [DataRow(".*", "a.txt", false)]
    [DataRow("*.*", "zz", false)]
    [DataRow("a?txt", "a.txt", true)]
    [DataRow("?", "zz", false)]
    [DataRow("[b]*", "b.rs", true)]
    [DataRow("[!b]*", "b.rs", false)]
    [DataRow("[!b]*", ".hid", true)]
    [DataRow("[^b]*", "b.rs", true)]
    [DataRow("[^b]*", "a.txt", false)]
    [DataRow("[a-b]*", "b.rs", true)]
    [DataRow("[a-b]*", "zz", false)]
    [DataRow("[a-]*", "a.txt", true)]
    [DataRow("[-a]*", "a.txt", true)]
    [DataRow("[]a]*", "a.txt", true)]
    [DataRow("[!]a]*", "a.txt", false)]
    [DataRow("[!]a]*", "[a", true)]
    [DataRow("[z-a]*", "a.txt", false)]
    [DataRow("[[]a", "[a", true)]
    [DataRow("b.r[!a-c]", "b.rs", true)]
    [DataRow("*[.]rs", "b.rs", true)]
    [DataRow("{a,d}*", "a.txt", false)]
    [DataRow("**", "zz", true)]
    [DataRow("**/a.txt", "a.txt", true)]
    [DataRow("**/a.txt", "b.rs", false)]
    [DataRow("a.txt/**", "a.txt", false)]
    [DataRow("*/a.txt", "a.txt", false)]
    public void IsMatch_MatchesAsEzaDoes(string pattern, string fileName, bool expected)
    {
        NameGlob? glob = NameGlob.TryParse(pattern);

        Assert.IsNotNull(glob);
        Assert.AreEqual(expected, glob.IsMatch(fileName));
    }

    // Past the names eza colours: ** stops only after a separator, and a pattern can hold one.
    [TestMethod]
    [DataRow("**/b", "a/b", true)]
    [DataRow("**/b", "ab", false)]
    [DataRow("a/**", "a/b/c", true)]
    public void IsMatch_WithSeparators_ResumesAnyComponentsOnlyAfterOne(string pattern, string path, bool expected)
    {
        NameGlob? glob = NameGlob.TryParse(pattern);

        Assert.IsNotNull(glob);
        Assert.AreEqual(expected, glob.IsMatch(path));
    }

    // Each of these coloured nothing on eza 0.23.5, while the entries beside it still applied.
    [TestMethod]
    [DataRow("[a")]
    [DataRow("[!]")]
    [DataRow("\\[a")]
    [DataRow("a**")]
    [DataRow("**a.txt")]
    [DataRow("***")]
    [DataRow("[")]
    [DataRow("[!")]
    public void TryParse_WithAPatternEzaRejects_ReturnsNull(string pattern) =>
        Assert.IsNull(NameGlob.TryParse(pattern));

    [TestMethod]
    public void TryParse_WithNull_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => NameGlob.TryParse(null!));

    [TestMethod]
    public void IsMatch_WithNull_Throws()
    {
        NameGlob? glob = NameGlob.TryParse("*");

        Assert.IsNotNull(glob);
        Assert.ThrowsExactly<ArgumentNullException>(() => glob.IsMatch(null!));
    }
}
