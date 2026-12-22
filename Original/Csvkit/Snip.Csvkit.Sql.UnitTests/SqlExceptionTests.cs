namespace Snip.Csvkit.Sql.UnitTests;

[TestClass]
public sealed class SqlExceptionTests
{
    [TestMethod]
    public void Constructor_AMessage_KeepsItExactly()
    {
        SqlException exception = new("unrecognized token: \"@\"");

        Assert.AreEqual("unrecognized token: \"@\"", exception.Message);
        Assert.AreEqual(PythonSqliteErrorClass.OperationalError, exception.PythonClass, "get_exception_class, Modules/_sqlite/util.c: SQLITE_ERROR.");
    }

    [TestMethod]
    public void Constructor_AMessageAndAPythonClass_KeepsBoth()
    {
        SqlException exception = new("datatype mismatch", PythonSqliteErrorClass.IntegrityError);

        Assert.AreEqual("datatype mismatch", exception.Message);
        Assert.AreEqual(PythonSqliteErrorClass.IntegrityError, exception.PythonClass);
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
