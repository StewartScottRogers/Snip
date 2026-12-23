namespace Snip.Miller.Verbs.Contracts;

[TestClass]
public sealed class VerbParseResultTests
{
    [TestMethod]
    public void Construct_Parsed_MakesTheTransformerWithTheSurroundings()
    {
        VerbSurroundings? given = null;
        VerbSurroundings surroundings = new VerbTestRun(new VerbEntry("sample", string.Empty, (_, _) => VerbParseResult.Help(string.Empty))).Surroundings();
        VerbParseResult result = VerbParseResult.Parsed(3, received =>
        {
            given = received;
            return null!;
        });

        result.Construct(surroundings);

        Assert.AreEqual((VerbParseOutcome.Parsed, 3), (result.Outcome, result.NextArgumentIndex));
        Assert.AreSame(surroundings, given);
    }

    [TestMethod]
    public void Construct_NotParsed_Throws()
    {
        VerbSurroundings surroundings = new VerbTestRun(new VerbEntry("sample", string.Empty, (_, _) => VerbParseResult.Help(string.Empty))).Surroundings();

        Assert.ThrowsExactly<InvalidOperationException>(() => VerbParseResult.Failed("mlr sample: no").Construct(surroundings));
    }
}
