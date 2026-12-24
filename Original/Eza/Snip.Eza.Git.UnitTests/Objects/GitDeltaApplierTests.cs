using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitDeltaApplierTests
{
    [TestMethod]
    public void Apply_CopiesAndInserts_BuildsTheTarget()
    {
        byte[] source = [.. Enumerable.Range(0, 300).Select(value => (byte)value)];
        byte[] delta = DeltaBuilder.Build(300, 6, DeltaBuilder.Copy(258, 2), DeltaBuilder.Insert(9, 9), DeltaBuilder.Copy(0, 2));

        byte[] target = GitDeltaApplier.Apply(source, delta);

        CollectionAssert.AreEqual(new byte[] { 2, 3, 9, 9, 0, 1 }, target);
    }

    [TestMethod]
    public void Apply_CopyWithNoSizeBytes_Copies65536Bytes()
    {
        byte[] source = new byte[0x10000];
        source[^1] = 7;
        byte[] delta = DeltaBuilder.Build(0x10000, 0x10000, [0x80]);

        byte[] target = GitDeltaApplier.Apply(source, delta);

        Assert.HasCount(0x10000, target);
        Assert.AreEqual(7, target[^1]);
    }

    [TestMethod]
    public void Apply_BaseSizeDiffers_Throws()
    {
        byte[] delta = DeltaBuilder.Build(4, 1, DeltaBuilder.Insert(1));

        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], delta));
    }

    [TestMethod]
    public void Apply_InstructionsShortOfTargetSize_Throws()
    {
        byte[] delta = DeltaBuilder.Build(3, 2, DeltaBuilder.Insert(1));

        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], delta));
    }

    [TestMethod]
    public void Apply_ReservedInstructionZero_Throws()
    {
        byte[] delta = [.. DeltaBuilder.Build(3, 1), 0];

        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], delta));
    }

    [TestMethod]
    public void Apply_CopyFromOutsideTheBase_Throws() =>
        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], DeltaBuilder.Build(3, 2, DeltaBuilder.Copy(2, 2))));

    [TestMethod]
    public void Apply_MoreThanTheTargetHolds_Throws() =>
        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], DeltaBuilder.Build(3, 1, DeltaBuilder.Copy(0, 2))));

    [TestMethod]
    public void Apply_CutShort_Throws()
    {
        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], [0x83]));
        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], [.. DeltaBuilder.Build(3, 4), 4, 1]));
    }

    [TestMethod]
    public void Apply_TargetLargerThanAnyCommitOrTree_Throws() =>
        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], DeltaBuilder.Build(3, int.MaxValue)));

    [TestMethod]
    public void Apply_SizeWithNoEnd_Throws() =>
        Assert.ThrowsExactly<InvalidDataException>(() => GitDeltaApplier.Apply(new byte[3], [.. Enumerable.Repeat((byte)0xff, 40)]));
}
