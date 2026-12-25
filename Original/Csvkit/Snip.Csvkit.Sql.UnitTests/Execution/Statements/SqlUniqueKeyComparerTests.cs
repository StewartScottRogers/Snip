using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>Which keys of a UNIQUE index are one key, and that keys which are alike only in part have hashes of their own.</summary>
[TestClass]
public sealed class SqlUniqueKeyComparerTests
{
    private const int Many = 1000;

    private static IEnumerable<object[]> EqualValues =>
    [
        ["BINARY", SqlValue.FromInteger(1), SqlValue.FromReal(1.0)],
        ["BINARY", SqlValue.FromInteger(0), SqlValue.FromReal(-0.0)],
        ["BINARY", SqlValue.FromText("a\0b"), SqlValue.FromText("a\0b")],
        ["BINARY", SqlValue.FromBlob([1, 2]), SqlValue.FromBlob([1, 2])],
        ["NOCASE", SqlValue.FromText("Ab"), SqlValue.FromText("aB")],
        ["NOCASE", SqlValue.FromText("ab\0é"), SqlValue.FromText("AB\0xy")],
        ["RTRIM", SqlValue.FromText("ab  "), SqlValue.FromText("ab")],
    ];

    private static IEnumerable<object[]> DifferentValues =>
    [
        ["BINARY", SqlValue.FromInteger(9007199254740993), SqlValue.FromReal(9007199254740992.0)],
        ["BINARY", SqlValue.FromText("1"), SqlValue.FromInteger(1)],
        ["BINARY", SqlValue.FromText("ab"), SqlValue.FromText("aB")],
        ["BINARY", SqlValue.FromText("ab"), SqlValue.FromText("ab ")],
        ["BINARY", SqlValue.FromText("a\0b"), SqlValue.FromText("a\0c")],
        ["BINARY", SqlValue.FromText("a"), SqlValue.FromBlob([97])],
        ["NOCASE", SqlValue.FromText("ab\0x"), SqlValue.FromText("ab\0xy")],
        ["NOCASE", SqlValue.FromText("É"), SqlValue.FromText("é")],
        ["RTRIM", SqlValue.FromText("ab\t"), SqlValue.FromText("ab")],
    ];

    [TestMethod]
    [DynamicData(nameof(EqualValues))]
    public void Equals_OneKeyUnderTheCollation_IsTrueAndHashesAlike(string collation, SqlValue left, SqlValue right)
    {
        SqlUniqueKeyComparer comparer = new([SqlCollations.Binary, SqlCollations.Find(collation)]);
        SqlValue[] leftKey = [SqlValue.FromInteger(7), left];
        SqlValue[] rightKey = [SqlValue.FromInteger(7), right];

        Assert.IsTrue(comparer.Equals(leftKey, rightKey));
        Assert.AreEqual(comparer.GetHashCode(leftKey), comparer.GetHashCode(rightKey));
    }

    [TestMethod]
    [DynamicData(nameof(DifferentValues))]
    public void Equals_TwoKeysUnderTheCollation_IsFalse(string collation, SqlValue left, SqlValue right)
    {
        SqlUniqueKeyComparer comparer = new([SqlCollations.Binary, SqlCollations.Find(collation)]);

        Assert.IsFalse(comparer.Equals([SqlValue.FromInteger(7), left], [SqlValue.FromInteger(7), right]));
    }

    // A file could otherwise hold keys that all share a hash, and each would be compared with every other.
    [TestMethod]
    [DataRow("BLOBs of one length")]
    [DataRow("texts alike up to a U+0000")]
    [DataRow("numbers whose halves differ by the same bits")]
    public void GetHashCode_KeysAlikeInPart_AreNotOneHash(string kind)
    {
        SqlUniqueKeyComparer comparer = new([SqlCollations.Binary]);

        int hashes = Enumerable.Range(1, Many).Select(number => comparer.GetHashCode([ValueOf(kind, number)])).Distinct().Count();

        Assert.IsGreaterThan(Many - 10, hashes);
    }

    private static SqlValue ValueOf(string kind, int number) => kind[0] switch
    {
        'B' => SqlValue.FromBlob(BitConverter.GetBytes(number)),
        't' => SqlValue.FromText(FormattableString.Invariant($"a\0{number}")),
        _ => SqlValue.FromReal(BitConverter.Int64BitsToDouble(((long)number << 32) | (uint)number)),
    };
}
