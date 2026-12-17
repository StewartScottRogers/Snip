namespace Snip.Miller.Dsl.Functions.TypingFunctions;

[TestClass]
public sealed class MillerTypeAssertionExceptionTests
{
    [TestMethod]
    public void Constructors_KeepMessageAndInnerException()
    {
        InvalidOperationException inner = new("inner");

        Assert.IsNotNull(new MillerTypeAssertionException().Message);
        Assert.AreEqual("m", new MillerTypeAssertionException("m").Message);
        Assert.AreSame(inner, new MillerTypeAssertionException("m", inner).InnerException);
    }

    [TestMethod]
    [DataRow(0L, 0L, "(stdin)", "mlr: is_int type-assertion failed at NR=0 FNR=0 FILENAME=(stdin)")]
    [DataRow(2L, 2L, "in.csv", "mlr: is_int type-assertion failed at NR=2 FNR=2 FILENAME=in.csv")]
    public void DescribeFailure_RecordLocation_GivesMillersErrorLine(long recordNumber, long fileRecordNumber, string fileName, string expected)
    {
        MillerTypeAssertionException exception = new("mlr: is_int type-assertion failed");

        string line = exception.DescribeFailure(recordNumber, fileRecordNumber, fileName);

        Assert.AreEqual(expected, line);
    }
}
