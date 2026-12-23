namespace Snip.Gdu.Storage;

[TestClass]
public sealed class AnalysisRecordTests
{
    /// <summary>As gdu 6.0.0 wrote it.</summary>
    [TestMethod]
    public void ToJson_WindowsPath_IsGdusRecord()
    {
        AnalysisRecord record = new(@"C:\é\t", AnalysisRecord.Complete);

        Assert.AreEqual("""{"format":1,"root":"C:\\é\\t","state":"complete"}""", record.ToJson());
        Assert.AreEqual(record, AnalysisRecord.Parse(record.ToJson()));
    }

    [TestMethod]
    [DataRow("junk")]
    [DataRow("[]")]
    [DataRow("{}")]
    [DataRow("""{"format":2,"root":"/t","state":"complete"}""")]
    [DataRow("""{"format":1.5,"root":"/t","state":"complete"}""")]
    [DataRow("""{"format":1,"root":3,"state":"complete"}""")]
    public void Parse_AnotherVersionsRecord_IsNull(string json) => Assert.IsNull(AnalysisRecord.Parse(json));
}
