using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class VerbParseResultTests
{
    [TestMethod]
    public void Construct_AfterFailure_Throws()
    {
        VerbParseResult result = VerbHarness.Parse("fill-down");

        Assert.ThrowsExactly<InvalidOperationException>(() => result.Construct());
    }

    [TestMethod]
    public void Construct_AfterHelp_Throws()
    {
        VerbParseResult result = VerbHarness.Parse("fill-down -h");

        Assert.ThrowsExactly<InvalidOperationException>(() => result.Construct());
    }

    [TestMethod]
    public void Construct_NullOptions_Throws()
    {
        VerbParseResult result = VerbHarness.Parse("fill-empty");

        Assert.ThrowsExactly<ArgumentNullException>(() => result.Construct(null!));
    }

    [TestMethod]
    public void Construct_MainFlagInference_FillEmptyUsesIt()
    {
        // mlr -S fill-empty -v 0 fills the string 0 (measured: --ojson writes "0").
        VerbParseResult result = VerbHarness.Parse("fill-empty -v 0");
        VerbConstructionOptions options = new() { InferType = MillerValue.FromString };

        IReadOnlyList<MillerMap> records = VerbHarness.Stream(result.Construct(options), DkvpText.Read("a="));

        Assert.AreEqual("a=string", DkvpText.WriteTypes(records));
    }

    [TestMethod]
    public void Construct_DefaultInference_FillEmptyFillsABoolean()
    {
        // mlr fill-empty -v true fills the boolean true (measured: --ojson writes it without quotes).
        IReadOnlyList<MillerMap> records = VerbHarness.Stream(VerbHarness.Parse("fill-empty -v true").Construct(), DkvpText.Read("a="));

        Assert.AreEqual(MillerValueKind.Boolean, records.Single().Get("a").Kind);
    }

    [TestMethod]
    public void Construct_Twice_GivesSeparateTransformers()
    {
        VerbParseResult result = VerbHarness.Parse("unsparsify");

        Assert.AreNotSame(result.Construct(), result.Construct());
    }
}
