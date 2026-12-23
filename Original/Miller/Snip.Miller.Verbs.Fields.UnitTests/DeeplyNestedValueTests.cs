namespace Snip.Miller.Verbs.Fields;

/// <summary>
/// The verbs that take a value's text, over arrays nested 100,000 deep, which mlr 6.24.0 reads; a walk of them
/// that calls itself ends the process in a stack overflow, which nothing can catch.
/// </summary>
[TestClass]
public sealed class DeeplyNestedValueTests
{
    private const int Levels = 100_000;

    [TestMethod]
    public void Sparsify_DeepValue_IsNotTheFiller() =>
        Assert.AreEqual(2, new VerbTestRun(SparsifyVerb.Entry).RunOn(VerbTestRun.DeepRecords(Levels)).Single().Count);

    /// <summary>Deeper than the widest indentation of a grouping key, whose text would not be the filler.</summary>
    [TestMethod]
    [DataRow(200, "x")]
    [DataRow(201, "a,x")]
    public void Sparsify_TextOfADeepValue_DropsThatValueOnly(int levels, string expectedNames)
    {
        string filler = MillerValueString.Of(VerbTestRun.DeepRecords(200).Single().Get("a"));

        MillerMap record = new VerbTestRun(SparsifyVerb.Entry).RunOn(VerbTestRun.DeepRecords(levels), "-s", filler).Single();

        Assert.AreEqual(expectedNames, string.Join(',', record.Names));
    }

    /// <summary>The name is the text, which grows with the square of the depth, so this goes less deep; the walk is the same at any depth.</summary>
    [TestMethod]
    public void Altkv_DeepValueAsName_GivesItsText() =>
        Assert.AreEqual(2 * 3_000 * 3_000, new VerbTestRun(AltkvVerb.Entry).RunOn(VerbTestRun.DeepRecords(3_000)).Single().Names.Single().Length);
}
