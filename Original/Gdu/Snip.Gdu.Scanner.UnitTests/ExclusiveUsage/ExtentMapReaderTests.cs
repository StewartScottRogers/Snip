namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>Extent maps built by hand from the kernel's <c>linux/fiemap.h</c>: no test disk has shared extents.</summary>
[TestClass]
public sealed class ExtentMapReaderTests
{
    private const uint Last = 0x0001;
    private const uint Shared = 0x2000;
    private const uint UnwrittenAndInline = 0x0A00;

    [TestMethod]
    public void Read_SeveralAnswers_AddsUpSharedAndOwnExtentsUpToTheLast()
    {
        ScriptedExtentMapCalls calls = new(
            ScriptedExtentMapCalls.Extents((0, 4096, 0), (8192, 100, Shared)),
            _ => ExtentMapReader.Interrupted,
            ScriptedExtentMapCalls.Extents((8292, 50, UnwrittenAndInline), (9000, 7, Shared | Last), (9007, 1000, 0)));

        UsageSplit? split = new ExtentMapReader(calls).Read("/f", 1, out bool fileSystemCannot);

        Assert.AreEqual(new UsageSplit(4146, 107), split);
        Assert.IsFalse(fileSystemCannot);
        Assert.AreEqual("open /f|ask 7 from 0|ask 7 from 8292|ask 7 from 8292|close 7", string.Join('|', calls.Log));
    }

    [TestMethod]
    public void Read_NoExtents_CountsNothing()
    {
        Assert.AreEqual(default(UsageSplit), Read(ScriptedExtentMapCalls.Extents()));
        Assert.AreEqual(new UsageSplit(5, 0), Read(ScriptedExtentMapCalls.Extents((0, 5, 0)), ScriptedExtentMapCalls.Extents()));
    }

    [TestMethod]
    [DataRow(ExtentMapReader.NotSupported, true)]
    [DataRow(ExtentMapReader.NoSuchRequest, true)]
    [DataRow(5, false)]
    public void Read_SystemRefuses_GivesNothingAndTellsWhetherTheFileSystemCannot(int error, bool expected)
    {
        ScriptedExtentMapCalls calls = new(_ => error);

        Assert.IsNull(new ExtentMapReader(calls).Read("/f", 1, out bool fileSystemCannot));
        Assert.AreEqual(expected, fileSystemCannot);
        Assert.AreEqual("close 7", calls.Log[^1]);
    }

    [TestMethod]
    public void Read_FileThatDoesNotOpen_AsksNothing()
    {
        ScriptedExtentMapCalls calls = new() { Descriptor = -1 };

        Assert.IsNull(new ExtentMapReader(calls).Read("/f", 1, out bool fileSystemCannot));
        Assert.IsFalse(fileSystemCannot);
        Assert.HasCount(1, calls.Log);
    }

    [TestMethod]
    public void Read_AnswerThatCannotBe_GivesNothing()
    {
        Assert.IsNull(Read(ScriptedExtentMapCalls.ExtentCount(257)), "more extents than there is room for");
        Assert.IsNull(Read(ScriptedExtentMapCalls.ExtentCount(uint.MaxValue)));
        Assert.IsNull(Read(ScriptedExtentMapCalls.Extents((0, 0, 0))), "a map that does not move on");
        Assert.IsNull(Read(ScriptedExtentMapCalls.Extents((0, 9, 0)), ScriptedExtentMapCalls.Extents((9, ulong.MaxValue, 0))), "an end past 64 bits");
    }

    private static UsageSplit? Read(params Func<byte[], int>[] steps) => new ExtentMapReader(new ScriptedExtentMapCalls(steps)).Read("/f", 1, out _);
}
