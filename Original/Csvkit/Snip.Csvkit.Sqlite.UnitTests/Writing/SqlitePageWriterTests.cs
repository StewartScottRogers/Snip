using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Page numbers, b-tree pages and overflow chains (fileformat2.html 1.2, 1.4, 1.6, 1.7).</summary>
[TestClass]
public sealed class SqlitePageWriterTests
{
    /// <summary>1.4: the page with the byte at 1073741824 is SQLite's lock-byte page: page 16385 of 65536-byte pages.</summary>
    [TestMethod]
    public void Allocate_AtTheLockBytePage_PassesItOver()
    {
        SqlitePageWriter pages = new(new MemoryStream(), 65536, 65536);

        uint[] numbers = [.. Enumerable.Range(0, 16385).Select(_ => pages.Allocate())];

        Assert.AreEqual(2u, numbers[0]);
        CollectionAssert.AreEqual(new uint[] { 16384, 16386, 16387 }, numbers[^3..]);
        Assert.AreEqual(16387u, pages.PageCount);
    }

    /// <summary>
    /// 1.8: page 2 and each page after the J it covers is a pointer-map page, J being the usable size / 5. 1.4 and 1.8: the
    /// one that would be the lock-byte page, as page 1048577 of 1024-byte pages would, is the page after it.
    /// </summary>
    [TestMethod]
    public void Allocate_WithAPointerMap_PassesItsPagesOver()
    {
        SqlitePageWriter pages = new(new MemoryStream(), 1024, 1024, hasPointerMap: true);

        uint[] numbers = [.. Enumerable.Range(0, 1_043_500).Select(_ => pages.Allocate())];

        Assert.AreEqual(3u, numbers[0]);
        Assert.IsFalse(numbers.Contains(207u), "the second pointer-map page");
        Assert.IsTrue(numbers.Contains(1_048_576u));
        Assert.IsFalse(numbers.Contains(1_048_577u), "the lock-byte page");
        Assert.IsFalse(numbers.Contains(1_048_578u), "the pointer-map page it moves");
        Assert.IsTrue(numbers.Contains(1_048_579u));
    }

    [TestMethod]
    public void AllocateRoot_WithoutAPointerMap_TakesTheNextPage()
    {
        SqlitePageWriter pages = new(new MemoryStream(), 512, 512);

        Assert.AreEqual(2u, pages.AllocateRoot());
    }

    /// <summary>1.6: a content area that starts at 65536 is written as 0.</summary>
    [TestMethod]
    public void WriteTreePage_EmptyLargestPage_WritesItsContentStartAsZero()
    {
        MemoryStream file = new();
        SqlitePageWriter pages = new(file, 65536, 65536);

        pages.WriteTreePage(2, 0x0D, [], null);

        byte[] bytes = file.ToArray();
        Assert.HasCount(2 * 65536, bytes);
        Assert.AreEqual("0D00000000000000", Convert.ToHexString(bytes.AsSpan(65536, 8)));
    }

    [TestMethod]
    public void WriteTreePage_InteriorPage_HoldsItsLastChildAndItsCellsFromTheEnd()
    {
        MemoryStream file = new();
        SqlitePageWriter pages = new(file, 512, 500);

        pages.WriteTreePage(2, 0x05, [new([0, 0, 0, 3, 1]), new([0, 0, 0, 4, 0x81, 2])], 9);

        byte[] page = file.ToArray()[512..];
        Assert.AreEqual("05" + "0000" + "0002" + "01E9" + "00" + "00000009" + "01EF" + "01E9" + "0000", Convert.ToHexString(page.AsSpan(0, 18)));
        Assert.AreEqual("000000048102" + "0000000301" + "000000000000000000000000", Convert.ToHexString(page.AsSpan(0x1E9)), "The reserved bytes stay zero.");
    }

    /// <summary>Observed: <c>PRAGMA integrity_check</c> counts 4 bytes for an index leaf's cell of 3, the shortest there is.</summary>
    [TestMethod]
    public void WriteTreePage_CellOfThreeBytes_TakesFour()
    {
        MemoryStream file = new();

        new SqlitePageWriter(file, 512, 512).WriteTreePage(2, 0x0A, [new([2, 2, 8]), new([2, 2, 9])], null);

        byte[] page = file.ToArray()[512..];
        Assert.AreEqual("0A" + "0000" + "0002" + "01F8" + "00" + "01FC" + "01F8", Convert.ToHexString(page.AsSpan(0, 12)));
        Assert.AreEqual("02020900" + "02020800", Convert.ToHexString(page.AsSpan(0x1F8)));
    }

    /// <summary>1.7: each page starts with the next one's number, 0 on the last, and may be filled to its last usable byte.</summary>
    [TestMethod]
    [DataRow(496, 2)]
    [DataRow(497, 3)]
    [DataRow(992, 3)]
    [DataRow(993, 4)]
    public void WriteOverflow_Content_FillsAChainOfPages(int length, int lastPage)
    {
        MemoryStream file = new();
        SqlitePageWriter pages = new(file, 512, 500);
        byte[] content = [.. Enumerable.Range(0, length).Select(index => (byte)(index % 251))];

        uint first = pages.WriteOverflow(content);

        byte[][] chain = [.. file.ToArray().Chunk(512).Skip(1)];
        Assert.AreEqual(2u, first);
        Assert.AreEqual((uint)lastPage, pages.PageCount);
        CollectionAssert.AreEqual(
            Enumerable.Range(3, lastPage - 2).Append(0).ToArray(),
            chain.Select(page => (int)page[3]).ToArray());
        CollectionAssert.AreEqual(content, chain.SelectMany(page => page[4..500]).Take(length).ToArray());
    }
}
