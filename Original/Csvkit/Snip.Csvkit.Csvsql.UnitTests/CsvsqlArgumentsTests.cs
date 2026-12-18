namespace Snip.Csvkit.Csvsql.UnitTests;

/// <summary>csvsql's <c>DIALECTS</c> and <c>main</c>'s checks (csvsql.py lines 16 and 119-140).</summary>
[TestClass]
public sealed class CsvsqlArgumentsTests
{
    [TestMethod]
    public void Dialects_AreSqlalchemysAll()
    {
        // SQLAlchemy 2.1.10 lib/sqlalchemy/dialects/__init__.py line 21.
        CollectionAssert.AreEqual(new object[] { "mssql", "mysql", "oracle", "postgresql", "sqlite" }, CsvsqlArguments.Dialects.ToArray());
    }

    [TestMethod]
    public void FindArgumentError_InsertWithConnection_Passes()
    {
        CsvsqlOptions options = new() { InputPaths = ["-"], ConnectionString = "sqlite://", Insert = true, Overwrite = true, CreateIfNotExists = true, BeforeInsert = "a", AfterInsert = "b", ChunkSize = 2 };

        Assert.IsNull(CsvsqlArguments.FindArgumentError(options));
    }

    [TestMethod]
    public void FindArgumentError_DialectBeforeInsert_IsReportedFirst()
    {
        CsvsqlOptions options = new() { InputPaths = ["-"], ConnectionString = "sqlite://", Dialect = "sqlite", NoCreate = true };

        Assert.AreEqual("The --dialect option is only valid when neither --db nor --query are specified.", CsvsqlArguments.FindArgumentError(options));
    }

    [TestMethod]
    public void FindArgumentError_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvsqlArguments.FindArgumentError(null!));
    }
}
