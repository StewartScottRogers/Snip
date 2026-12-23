using Snip.Decompression.Lzma;

namespace Snip.Decompression.UnitTests;

/// <summary>The window that matches copy from, against the whole text it was given.</summary>
[TestClass]
public sealed class LzmaWindowTests
{
    [TestMethod]
    [DataRow(4096u, 4000)]
    [DataRow(150_000u, 149_999)]
    [DataRow(200_000u, 100_000)]
    public void CopyFromBack_TextLongerThanTheWindow_CopiesWhatWasWritten(uint size, int distance)
    {
        LzmaWindow window = new(size);
        List<byte> expected = [];
        List<byte> taken = [];
        for (int index = 0; expected.Count < 500_000; index++)
        {
            byte value = (byte)(index * 7);
            window.Write(value);
            expected.Add(value);
            if (distance < expected.Count)
            {
                window.CopyFromBack((uint)distance, 100);
                expected.AddRange(expected.GetRange(expected.Count - distance - 1, 100));
            }

            byte[] block = [.. Enumerable.Repeat(value, 300)];
            window.Write(block);
            expected.AddRange(block);
            if (window.HasFullSegment)
            {
                taken.AddRange(Decompressed.Join(window.TakeNew()));
            }
        }

        taken.AddRange(Decompressed.Join(window.TakeNew()));
        Assert.AreEqual(expected.Count, window.Length);
        CollectionAssert.AreEqual(expected, taken);
    }

    [TestMethod]
    public void CopyFromBack_OverlappingBytes_RepeatsThem()
    {
        LzmaWindow window = new(4096);
        window.Write("ab"u8);

        window.CopyFromBack(1, 5);

        CollectionAssert.AreEqual("abababa"u8.ToArray(), Decompressed.Join(window.TakeNew()));
        Assert.IsEmpty(window.TakeNew());
    }

    [TestMethod]
    public void CopyFromBack_OutsideTheWindow_IsCorrupt()
    {
        LzmaWindow window = new(4096);
        window.Write("ab"u8);
        DataErrorAssert.IsCorrupt(() => window.CopyFromBack(2, 1));

        window.Write(new byte[5000]);
        window.CopyFromBack(4095, 1);
        DataErrorAssert.IsCorrupt(() => window.CopyFromBack(4096, 1));

        window.Clear();
        DataErrorAssert.IsCorrupt(() => window.CopyFromBack(0, 1));
    }

    [TestMethod]
    public void CopyFromBack_FartherThanTheMostThatIsHeld_IsWindowTooLarge()
    {
        LzmaWindow window = new(uint.MaxValue, LzmaWindow.SmallestLimit);
        for (int written = 0; written <= LzmaWindow.SmallestLimit; written += 1000)
        {
            window.Write(new byte[1000]);
        }

        window.CopyFromBack(LzmaWindow.SmallestLimit - 1, 1);

        DataErrorAssert.Is(CompressedDataError.WindowTooLarge, () => window.CopyFromBack(LzmaWindow.SmallestLimit, 1));
    }
}
