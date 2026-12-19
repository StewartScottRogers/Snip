using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Top;

[TestClass]
public sealed class TopKeeperTests
{
    [TestMethod]
    [DataRow(new long[] { 5, 1, 4, 2, 3 }, true, new long[] { 5, 4, 3 })]
    [DataRow(new long[] { 1, 2, 3, 4, 5 }, true, new long[] { 5, 4, 3 })]
    [DataRow(new long[] { 3, 3, 1, 3, 2, 4 }, true, new long[] { 4, 3, 3 })]
    [DataRow(new long[] { 9, 1, 5, 3, 7, 2 }, false, new long[] { 1, 2, 3 })]
    [DataRow(new long[] { 4 }, true, new long[] { 4 })]
    public void Add_Values_KeepsTheTopInOrder(long[] values, bool keepLargest, long[] expected)
    {
        TopKeeper keeper = new(3, keepLargest);

        foreach (long value in values)
        {
            keeper.Add(MillerValue.FromInt(value), null);
        }

        CollectionAssert.AreEqual(expected, Kept(keeper));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Add_ManySequences_KeepsWhatSortingWouldKeep(bool keepLargest)
    {
        Random random = new(171);
        for (int trial = 0; trial < 500; trial++)
        {
            int capacity = random.Next(1, 7);
            long[] values = [.. Enumerable.Range(0, random.Next(1, 15)).Select(_ => (long)random.Next(0, 8))];
            TopKeeper keeper = new(capacity, keepLargest);

            foreach (long value in values)
            {
                keeper.Add(MillerValue.FromInt(value), null);
            }

            IEnumerable<long> sorted = keepLargest ? values.OrderDescending() : values.Order();
            CollectionAssert.AreEqual(sorted.Take(capacity).ToArray(), Kept(keeper), string.Join(",", values));
        }
    }

    private static long[] Kept(TopKeeper keeper) => [.. Enumerable.Range(0, keeper.Size).Select(rank => keeper.ValueAt(rank).IntValue)];
}
