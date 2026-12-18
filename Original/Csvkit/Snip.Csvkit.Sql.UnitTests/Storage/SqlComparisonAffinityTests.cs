using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// Affinity applied before a comparison: <c>datatype3.html</c> section 4.2 ("Type Conversions Prior To Comparison")
/// and section 4.3 ("Comparison Example"), SQLite 3.50.4 documentation.
/// </summary>
[TestClass]
public sealed class SqlComparisonAffinityTests
{
    [TestMethod]
    [DataRow(SqlAffinity.Integer, SqlAffinity.Text, SqlAffinity.None, SqlAffinity.Numeric, DisplayName = "Rule 1: INTEGER against TEXT")]
    [DataRow(SqlAffinity.Real, SqlAffinity.Blob, SqlAffinity.None, SqlAffinity.Numeric, DisplayName = "Rule 1: REAL against BLOB")]
    [DataRow(SqlAffinity.None, SqlAffinity.Numeric, SqlAffinity.Numeric, SqlAffinity.None, DisplayName = "Rule 1: no affinity against NUMERIC")]
    [DataRow(SqlAffinity.Numeric, SqlAffinity.Integer, SqlAffinity.None, SqlAffinity.None, DisplayName = "Rule 1 needs the other operand not numeric")]
    [DataRow(SqlAffinity.Text, SqlAffinity.None, SqlAffinity.None, SqlAffinity.Text, DisplayName = "Rule 2: TEXT against no affinity")]
    [DataRow(SqlAffinity.None, SqlAffinity.Text, SqlAffinity.Text, SqlAffinity.None, DisplayName = "Rule 2: no affinity against TEXT")]
    [DataRow(SqlAffinity.Text, SqlAffinity.Blob, SqlAffinity.None, SqlAffinity.None, DisplayName = "Rule 3: TEXT against BLOB, as is")]
    [DataRow(SqlAffinity.Text, SqlAffinity.Text, SqlAffinity.None, SqlAffinity.None, DisplayName = "Rule 3: TEXT against TEXT, as is")]
    [DataRow(SqlAffinity.None, SqlAffinity.None, SqlAffinity.None, SqlAffinity.None, DisplayName = "Rule 3: no affinity on either side")]
    public void ToApply_TwoOperandAffinities_FollowsTheRulesInOrder(SqlAffinity left, SqlAffinity right, SqlAffinity expectedLeft, SqlAffinity expectedRight)
    {
        (SqlAffinity appliedLeft, SqlAffinity appliedRight) = SqlComparisonAffinity.ToApply(left, right);

        Assert.AreEqual(expectedLeft, appliedLeft);
        Assert.AreEqual(expectedRight, appliedRight);
    }

    /// <summary>
    /// Section 4.3: <c>t1(a TEXT, b NUMERIC, c BLOB, d)</c> holds '500', '500', '500', 500; each column is compared
    /// with 40, 60 and 600 as numbers and as text, commuted or not.
    /// </summary>
    [TestMethod]
    [DataRow("'500'", SqlAffinity.Text, "40", "60", "600", "0|1|1", DisplayName = "4.3: a < 40, a < 60, a < 600")]
    [DataRow("'500'", SqlAffinity.Text, "'40'", "'60'", "'600'", "0|1|1", DisplayName = "4.3: a < '40', a < '60', a < '600'")]
    [DataRow("500", SqlAffinity.Numeric, "40", "60", "600", "0|0|1", DisplayName = "4.3: b < 40, b < 60, b < 600")]
    [DataRow("500", SqlAffinity.Numeric, "'40'", "'60'", "'600'", "0|0|1", DisplayName = "4.3: b < '40', b < '60', b < '600'")]
    [DataRow("'500'", SqlAffinity.Blob, "40", "60", "600", "0|0|0", DisplayName = "4.3: c < 40, c < 60, c < 600")]
    [DataRow("'500'", SqlAffinity.Blob, "'40'", "'60'", "'600'", "0|1|1", DisplayName = "4.3: c < '40', c < '60', c < '600'")]
    [DataRow("500", SqlAffinity.Blob, "40", "60", "600", "0|0|1", DisplayName = "4.3: d < 40, d < 60, d < 600")]
    [DataRow("500", SqlAffinity.Blob, "'40'", "'60'", "'600'", "1|1|1", DisplayName = "4.3: d < '40', d < '60', d < '600'")]
    public void LessThan_Section43Example_GivesTheDocumentedResults(string stored, SqlAffinity column, string first, string second, string third, string expected)
    {
        SqlValue value = StoredValues.Literal(stored);

        string results = string.Join('|', new[] { first, second, third }.Select(literal => LessThan(value, column, StoredValues.Literal(literal))));
        string commuted = string.Join('|', new[] { first, second, third }.Select(literal => GreaterThan(StoredValues.Literal(literal), value, column)));

        Assert.AreEqual(expected, results);
        Assert.AreEqual(expected, commuted, "4.3: the results are the same if the comparisons are commuted.");
    }

    [TestMethod]
    public void Apply_NumericAffinityToABlob_LeavesItUnconverted()
    {
        (SqlAffinity _, SqlAffinity right) = SqlComparisonAffinity.ToApply(SqlAffinity.Numeric, SqlAffinity.Blob);

        SqlValue blob = SqlAffinityConversion.Apply(SqlValue.FromBlob("12"u8), right);

        Assert.AreEqual(SqlStorageClass.Blob, blob.StorageClass, "Observed: a NUMERIC column holding 12 does not equal x'3132'.");
    }

    /// <summary>A column of <paramref name="column"/> affinity compared with a literal, which has no affinity.</summary>
    private static int LessThan(SqlValue columnValue, SqlAffinity column, SqlValue literal)
    {
        (SqlAffinity left, SqlAffinity right) = SqlComparisonAffinity.ToApply(column, SqlAffinity.None);
        int order = SqlValueComparer.Binary.Compare(SqlAffinityConversion.Apply(columnValue, left), SqlAffinityConversion.Apply(literal, right));
        return order < 0 ? 1 : 0;
    }

    private static int GreaterThan(SqlValue literal, SqlValue columnValue, SqlAffinity column)
    {
        (SqlAffinity left, SqlAffinity right) = SqlComparisonAffinity.ToApply(SqlAffinity.None, column);
        int order = SqlValueComparer.Binary.Compare(SqlAffinityConversion.Apply(literal, left), SqlAffinityConversion.Apply(columnValue, right));
        return order > 0 ? 1 : 0;
    }
}
