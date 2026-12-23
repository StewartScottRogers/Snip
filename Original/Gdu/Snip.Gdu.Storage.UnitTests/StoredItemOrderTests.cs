namespace Snip.Gdu.Storage;

[TestClass]
public sealed class StoredItemOrderTests
{
    [TestMethod]
    public void Compare_Items_OrdersByParentThenUtf8NameThenId()
    {
        // U+FF5E sorts before the emoji in UTF-8 and after it in UTF-16.
        StoredItem[] expected =
        [
            Item(9, null, "z"),
            Item(8, 1, "B"),
            Item(7, 1, "a"),
            Item(6, 1, "ab"),
            Item(2, 1, "é"),
            Item(3, 1, "é"),
            Item(5, 1, "\uFF5E"),
            Item(4, 1, "\U0001F600"),
            Item(10, 1, "\uDCFF"),
            Item(1, 2, "A"),
        ];

        CollectionAssert.AreEqual(expected, expected.Reverse().Order(StoredItemOrder.Instance).ToArray());
    }

    private static StoredItem Item(long id, long? parent, string name) => new(id, parent, name, false, 0, 0, 0, 1, 0, ' ');
}
