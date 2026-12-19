using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// The affinity of a declared type: <c>datatype3.html</c> section 3.1 ("Determination Of Column Affinity", five rules
/// in order) and section 3.1.1 ("Affinity Name Examples"), SQLite 3.50.4 documentation.
/// </summary>
[TestClass]
public sealed class SqlTypeAffinityTests
{
    [TestMethod]
    [DataRow("INT")]
    [DataRow("INTEGER")]
    [DataRow("TINYINT")]
    [DataRow("SMALLINT")]
    [DataRow("MEDIUMINT")]
    [DataRow("BIGINT")]
    [DataRow("UNSIGNED BIG INT")]
    [DataRow("INT2")]
    [DataRow("INT8")]
    [DataRow("CHARINT", DisplayName = "3.1: CHARINT matches rules 1 and 2; rule 1 takes precedence")]
    [DataRow("FLOATING POINT", DisplayName = "3.1.1: INT at the end of POINT gives INTEGER, not REAL")]
    [DataRow("integer", DisplayName = "Lower case matches")]
    public void OfDeclaredType_ContainsInt_IsIntegerByRule1(string declaredType)
    {
        SqlAffinity affinity = SqlTypeAffinity.OfDeclaredType(declaredType);

        Assert.AreEqual(SqlAffinity.Integer, affinity);
    }

    [TestMethod]
    [DataRow("CHARACTER(20)")]
    [DataRow("VARCHAR(255)")]
    [DataRow("VARYING CHARACTER(255)")]
    [DataRow("NCHAR(55)")]
    [DataRow("NATIVE CHARACTER(70)")]
    [DataRow("NVARCHAR(100)")]
    [DataRow("TEXT")]
    [DataRow("CLOB")]
    [DataRow("Text", DisplayName = "Mixed case matches")]
    public void OfDeclaredType_ContainsCharClobOrText_IsTextByRule2(string declaredType)
    {
        SqlAffinity affinity = SqlTypeAffinity.OfDeclaredType(declaredType);

        Assert.AreEqual(SqlAffinity.Text, affinity);
    }

    [TestMethod]
    [DataRow("BLOB")]
    [DataRow("", DisplayName = "No datatype specified")]
    [DataRow(null, DisplayName = "No datatype at all")]
    public void OfDeclaredType_ContainsBlobOrNoType_IsBlobByRule3(string? declaredType)
    {
        SqlAffinity affinity = SqlTypeAffinity.OfDeclaredType(declaredType);

        Assert.AreEqual(SqlAffinity.Blob, affinity);
    }

    [TestMethod]
    [DataRow("REAL")]
    [DataRow("DOUBLE")]
    [DataRow("DOUBLE PRECISION")]
    [DataRow("FLOAT")]
    public void OfDeclaredType_ContainsRealFloaOrDoub_IsRealByRule4(string declaredType)
    {
        SqlAffinity affinity = SqlTypeAffinity.OfDeclaredType(declaredType);

        Assert.AreEqual(SqlAffinity.Real, affinity);
    }

    [TestMethod]
    [DataRow("NUMERIC")]
    [DataRow("DECIMAL(10,5)")]
    [DataRow("BOOLEAN")]
    [DataRow("DATE")]
    [DataRow("DATETIME")]
    [DataRow("STRING", DisplayName = "3.1.1: STRING has NUMERIC affinity, not TEXT")]
    [DataRow("\u0131nt", DisplayName = "A dotless i is not an ASCII i: only ASCII letters fold")]
    public void OfDeclaredType_MatchesNoOtherRule_IsNumericByRule5(string declaredType)
    {
        SqlAffinity affinity = SqlTypeAffinity.OfDeclaredType(declaredType);

        Assert.AreEqual(SqlAffinity.Numeric, affinity);
    }
}
