namespace Snip.Csvkit.Sql.UnitTests;

[TestClass]
public sealed class SqlExceptionTests
{
    [TestMethod]
    public void Constructor_AMessage_KeepsItExactly()
    {
        SqlException exception = new("unrecognized token: \"@\"");

        Assert.AreEqual("unrecognized token: \"@\"", exception.Message);
    }

    [TestMethod]
    public void Constructor_AMessageAndACause_KeepsBoth()
    {
        InvalidOperationException cause = new("cause");

        SqlException exception = new("no such table: t", cause);

        Assert.AreEqual("no such table: t", exception.Message);
        Assert.AreSame(cause, exception.InnerException);
    }

    [TestMethod]
    public void Constructor_NoMessage_HasNoCause()
    {
        SqlException exception = new();

        Assert.IsNull(exception.InnerException);
    }
}
