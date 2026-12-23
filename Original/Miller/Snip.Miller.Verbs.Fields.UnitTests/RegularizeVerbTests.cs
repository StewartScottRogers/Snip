namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class RegularizeVerbTests
{
    [TestMethod]
    public void Run_SameNamesInAnotherOrder_TakesTheFirstOrder() =>
        Assert.AreEqual("c=1,a=2\na=3,d=4\nc=6,a=5\na=8,d=7\n", new VerbTestRun(RegularizeVerb.Entry).Run("c=1,a=2\na=3,d=4\na=5,c=6\nd=7,a=8\n"));

    [TestMethod]
    public void Transform_CommaInAName_PanicsWhereTwoSetsOfNamesLookTheSame()
    {
        RegularizeTransformer transformer = new();
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
        transformer.TransformRecord(TransformerRun.Map(("a", MillerValue.Empty), ("b", MillerValue.Empty)), context, new RecordListSink());

        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(
            () => transformer.TransformRecord(TransformerRun.Map(("a,b", MillerValue.Empty)), context, new RecordListSink()));

        Assert.AreEqual("panic: runtime error: invalid memory address or nil pointer dereference\n", exception.StandardErrorText);
        Assert.AreEqual(2, exception.ExitCode);
    }

    [TestMethod]
    public void Parse_UnknownFlag_IsRefusedWithoutTheUsage() =>
        Assert.AreEqual("mlr regularize: option \"-q\" not recognized\n", new VerbTestRun(RegularizeVerb.Entry).Parse("-q").StandardError);
}
