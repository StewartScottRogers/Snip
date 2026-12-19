using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// Boolean expressions: sqlite.org <c>lang_expr.html</c> section 14, SQLite 3.50.4 documentation: "the values NULL,
/// 0.0, 0, 'english' and '0' are all considered to be false. Values 1, 1.0, 0.1, -0.1 and '1english' are considered to
/// be true."
/// </summary>
[TestClass]
public sealed class SqlTruthTests
{
    [TestMethod]
    [DataRow("0.0", false)]
    [DataRow("0", false)]
    [DataRow("'english'", false)]
    [DataRow("'0'", false)]
    [DataRow("1", true)]
    [DataRow("1.0", true)]
    [DataRow("0.1", true)]
    [DataRow("-0.1", true)]
    [DataRow("'1english'", true)]
    [DataRow("x'31'", true)]
    public void IsTrue_SectionFourteenValues_AreAsListed(string literal, bool expected)
    {
        bool? truth = SqlTruth.IsTrue(StoredValues.Literal(literal));

        Assert.AreEqual(expected, truth);
    }

    [TestMethod]
    public void IsTrue_Null_IsUnknown()
    {
        bool? truth = SqlTruth.IsTrue(SqlValue.Null);

        Assert.IsNull(truth);
    }

    [TestMethod]
    [DataRow(true, "integer:1")]
    [DataRow(false, "integer:0")]
    [DataRow(null, "null")]
    public void ToValue_Truth_IsOneZeroOrNull(bool? truth, string expected)
    {
        string value = StoredValues.Describe(SqlTruth.ToValue(truth));

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void IsTrue_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlTruth.IsTrue(null!));
    }
}
