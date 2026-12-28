using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>nest --implode</c> of an array nested 100,000 deep beside a short value. The message gives the length of the joined
/// text, so the run stopped before the deep value's own text was made.
/// </summary>
[TestClass]
public sealed class NestImplodeTooLongTextTests
{
    private const string Message = "mlr: a text joined from several values would be 20000000002 characters, which is too long.";

    /// <summary>Across records the values come one at a time, so one too long on its own is refused as such.</summary>
    [TestMethod]
    public void TransformRecord_AcrossRecords_Throws()
    {
        IRecordTransformer transformer = VerbHarness.Parse("nest --implode --values --across-records -f a --nested-fs ;").Construct();

        MillerTextTooLongException exception = Assert.ThrowsExactly<MillerTextTooLongException>(
            () => VerbHarness.Stream(transformer, [Record(("a", MillerValue.FromInt(1))), Record(("a", Deep()))]));

        Assert.AreEqual("mlr: a deeply nested value's JSON text would be 20000000000 characters, which is too long.", exception.Message);
    }

    [TestMethod]
    [DataRow("nest --implode --values --across-fields -f a --nested-fs ;")]
    [DataRow("nest --implode --values --across-fields -r ^a_ -o a --nested-fs ;")]
    public void TransformRecord_AcrossFields_Throws(string commandLine) =>
        AssertTooLong(commandLine, Record(("a_1", MillerValue.FromInt(1)), ("a_2", Deep())));

    private static void AssertTooLong(string commandLine, params MillerMap[] records)
    {
        MillerTextTooLongException exception = Assert.ThrowsExactly<MillerTextTooLongException>(
            () => VerbHarness.Stream(VerbHarness.Parse(commandLine).Construct(), records));

        Assert.AreEqual(Message, exception.Message);
    }

    private static MillerMap Record(params (string Name, MillerValue Value)[] fields)
    {
        MillerMap record = new();
        foreach ((string name, MillerValue value) in fields)
        {
            record.Put(name, value);
        }

        return record;
    }

    private static MillerValue Deep()
    {
        MillerValue nested = MillerValue.FromArray([]);
        for (int level = 1; level < 100_000; level++)
        {
            nested = MillerValue.FromArray([nested]);
        }

        return nested;
    }
}
