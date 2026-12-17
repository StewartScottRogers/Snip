namespace Snip.Bat.Options;

[TestClass]
public sealed class BatSimilarArgumentTests
{
    [TestMethod]
    [DataRow("", "", 1.0)]
    [DataRow("a", "", 0.0)]
    [DataRow("abc", "xyz", 0.0)]
    [DataRow("martha", "marhta", 0.9444444444444445)]
    [DataRow("dwayne", "duane", 0.8222222222222223)]
    public void Jaro_TwoStrings_MatchesTheStrsimCrate(string first, string second, double expected)
    {
        double similarity = BatSimilarArgument.Jaro(first, second);

        Assert.AreEqual(expected, similarity, 1e-12);
    }

    [TestMethod]
    public void Suggest_NothingSimilar_ReturnsNull()
    {
        (string Name, BatArgumentSpec Spec)? suggestion = BatSimilarArgument.Suggest(BatArgumentTables.Main, "qqqq");

        Assert.IsNull(suggestion);
    }

    [TestMethod]
    public void Suggest_TwoEquallySimilar_TakesTheLater()
    {
        BatCommandDefinition definition = new(string.Empty, true,
            [new BatArgumentSpec("abx", null, BatArgumentKind.Flag), new BatArgumentSpec("aby", null, BatArgumentKind.Flag)]);

        (string Name, BatArgumentSpec Spec)? suggestion = BatSimilarArgument.Suggest(definition, "abz");

        Assert.AreEqual("aby", suggestion?.Name);
    }
}
