namespace Snip.Miller.Records;

[TestClass]
public sealed class RecordContextTests
{
    [TestMethod]
    public void HeaderFieldNames_NotSet_IsNull()
    {
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };

        IReadOnlyList<string>? header = context.HeaderFieldNames;

        Assert.IsNull(header);
    }

    [TestMethod]
    public void HeaderFieldNames_Set_KeepsNamesInOrder()
    {
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "in.csv", FileNumber = 1, HeaderFieldNames = ["a", "b"] };

        IReadOnlyList<string>? header = context.HeaderFieldNames;

        CollectionAssert.AreEqual(new[] { "a", "b" }, header!.ToArray());
    }
}
