using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>The five storage classes: <c>datatype3.html</c> section 2, "Storage Classes and Datatypes".</summary>
[TestClass]
public sealed class SqlValueTests
{
    [TestMethod]
    public void Null_IsTheNullStorageClass()
    {
        SqlValue value = SqlValue.Null;

        Assert.AreEqual(SqlStorageClass.Null, value.StorageClass);
        Assert.IsTrue(value.IsNull);
        Assert.IsFalse(value.IsNumeric);
        Assert.AreEqual("null", value.ToString());
    }

    [TestMethod]
    public void FromInteger_KeepsTheSigned64BitInteger()
    {
        SqlValue value = SqlValue.FromInteger(long.MinValue);

        Assert.AreEqual(SqlStorageClass.Integer, value.StorageClass);
        Assert.AreEqual(long.MinValue, value.Integer);
        Assert.IsTrue(value.IsNumeric);
        Assert.IsFalse(value.IsNull);
        Assert.AreEqual("integer", value.ToString());
    }

    [TestMethod]
    public void FromReal_KeepsTheDouble()
    {
        SqlValue value = SqlValue.FromReal(2.5);

        Assert.AreEqual(SqlStorageClass.Real, value.StorageClass);
        Assert.AreEqual(2.5, value.Real);
        Assert.IsTrue(value.IsNumeric);
        Assert.AreEqual("real", value.ToString());
    }

    [TestMethod]
    public void FromReal_NaN_IsNull()
    {
        SqlValue value = SqlValue.FromReal(double.NaN);

        Assert.AreSame(SqlValue.Null, value, "Observed, sqlite3 3.50.4: typeof(1e400 - 1e400) is null.");
    }

    [TestMethod]
    public void FromText_KeepsTheString()
    {
        SqlValue value = SqlValue.FromText("abc");

        Assert.AreEqual(SqlStorageClass.Text, value.StorageClass);
        Assert.AreEqual("abc", value.Text);
        Assert.IsFalse(value.IsNumeric);
        Assert.AreEqual("text", value.ToString());
    }

    [TestMethod]
    public void FromText_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlValue.FromText(null!));
    }

    [TestMethod]
    public void FromBlob_KeepsACopyOfTheBytes()
    {
        byte[] bytes = [0x05, 0x00];

        SqlValue value = SqlValue.FromBlob(bytes);
        bytes[0] = 0xFF;

        Assert.AreEqual(SqlStorageClass.Blob, value.StorageClass);
        CollectionAssert.AreEqual(new byte[] { 0x05, 0x00 }, value.Blob.ToArray());
        Assert.AreEqual("blob", value.ToString());
    }

    [TestMethod]
    public void Integer_OfText_Throws()
    {
        SqlValue value = SqlValue.FromText("1");

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => value.Integer);

        Assert.AreEqual("A text value has no integer content.", exception.Message);
    }

    [TestMethod]
    public void Real_OfInteger_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => SqlValue.FromInteger(1).Real);
    }

    [TestMethod]
    public void Text_OfNull_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => SqlValue.Null.Text);
    }

    /// <summary>Each value is one a database file holds differently from all the others, though SQL finds some equal.</summary>
    [TestMethod]
    public void AreIdentical_ValuesAFileHoldsApart_AreEachIdenticalOnlyToThemselves()
    {
        SqlValue[] values = [.. DistinctValues()];
        SqlValue[] again = [.. DistinctValues()];

        for (int left = 0; left < values.Length; left++)
        {
            for (int right = 0; right < again.Length; right++)
            {
                Assert.AreEqual(left == right, SqlValue.AreIdentical(values[left], again[right]), $"{left} and {right}");
            }
        }
    }

    private static IEnumerable<SqlValue> DistinctValues() =>
    [
        SqlValue.Null,
        SqlValue.FromInteger(5),
        SqlValue.FromInteger(6),
        SqlValue.FromReal(5),
        SqlValue.FromReal(0.0),
        SqlValue.FromReal(-0.0),
        SqlValue.FromText("a"),
        SqlValue.FromText("A"),
        SqlValue.FromBlob("a"u8),
        SqlValue.FromBlob([]),
    ];

    [TestMethod]
    public void Blob_OfReal_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => SqlValue.FromReal(1).Blob);
    }
}
