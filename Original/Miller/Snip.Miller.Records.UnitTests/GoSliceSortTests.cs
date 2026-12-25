namespace Snip.Miller.Records;

[TestClass]
public sealed class GoSliceSortTests
{
    [TestMethod]
    public void Sort_LimitZero_HeapSorts()
    {
        int[] items = [.. Enumerable.Range(0, 40).Select(index => (index * 17) % 40)];

        GoSliceSorter<int>.Sort(items, (left, right) => left < right, 0, CancellationToken.None);

        CollectionAssert.AreEqual(Enumerable.Range(0, 40).ToArray(), items);
    }

    [TestMethod]
    public void Sort_ShapedInputs_Sorts()
    {
        foreach (int[] items in ShapedInputs())
        {
            int[] expected = [.. items.Order()];

            GoSliceSort.Sort(items, (left, right) => left < right);

            CollectionAssert.AreEqual(expected, items);
        }
    }

    [TestMethod]
    public void Sort_CancelledAtAComparison_MakesNoOther()
    {
        using CancellationTokenSource cancelling = new();
        int comparisons = 0;

        Assert.ThrowsExactly<OperationCanceledException>(() => GoSliceSort.Sort(
            [.. Enumerable.Range(0, 1000).Reverse()],
            (left, right) =>
            {
                if (++comparisons == 5)
                {
                    cancelling.Cancel();
                }

                return left < right;
            },
            cancelling.Token));

        Assert.AreEqual(5, comparisons);
    }

    private static IEnumerable<int[]> ShapedInputs()
    {
        yield return [.. Enumerable.Range(0, 200).Reverse()];
        yield return [.. Enumerable.Range(0, 200)];
        yield return [.. Enumerable.Range(0, 200).Select(index => index == 100 ? -1 : index)];
        yield return [.. Enumerable.Range(0, 200).Select(index => index == 130 ? -1 : index)];
        yield return [.. Enumerable.Range(0, 200).Select(index => index % 3)];
        yield return [.. Enumerable.Range(0, 300).Select(index => (index * 7919) % 101)];
        yield return [.. Enumerable.Range(0, 300).Select(index => index < 290 ? 0 : 300 - index)];
        yield return [.. Enumerable.Range(0, 100).Select(index => index % 2 == 0 ? index : 100 - index)];
    }
}
