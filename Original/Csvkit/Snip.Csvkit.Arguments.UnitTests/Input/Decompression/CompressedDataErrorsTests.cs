using System.Buffers.Binary;
using Snip.Csvkit.Arguments.Input.Decompression;
using Snip.Decompression;
using Snip.Decompression.UnitTests;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>The Python exception for each thing the shared decoders can find wrong in a file.</summary>
[TestClass]
public sealed class CompressedDataErrorsTests
{
    [TestMethod]
    public void FromBzip2_EachError_IsPythons()
    {
        PythonErrorAssert.IsInvalidBzip2(() => CompressedFile.DecompressBzip2("BZh0"u8.ToArray()));
        PythonErrorAssert.IsTruncated(() => CompressedFile.DecompressBzip2("BZh9"u8.ToArray()));
    }

    [TestMethod]
    public void FromLzma_DataThatIsNotXzOrTruncatedOrDamaged_IsPythonsError()
    {
        byte[] damaged = [.. CompressedFixtures.SmallXzWithCrc64];
        damaged[^1] ^= 1;

        PythonErrorAssert.IsUnsupportedLzmaFormat(() => CompressedFile.DecompressXz(CompressedFixtures.SmallBytes));
        PythonErrorAssert.IsTruncated(() => CompressedFile.DecompressXz(CompressedFixtures.SmallXzWithCrc64[..^1]));
        PythonErrorAssert.IsCorruptLzma(() => CompressedFile.DecompressXz(damaged));
    }

    [TestMethod]
    public void FromLzma_ReservedStreamFlags_AreUnsupportedOptions()
    {
        // The header of an xz stream whose first flag byte is 1, with the CRC-32 of its flags.
        byte[] header = [0xFD, .. "7zXZ"u8, 0, 1, 0, 0, 0, 0, 0];
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), 0x58C223BE);

        PythonErrorAssert.IsUnsupportedLzmaOptions(() => CompressedFile.DecompressXz(header));
    }

    [TestMethod]
    public void FromLzma_DeltaOrBranchFilter_IsNotImplementedYet()
    {
        PythonErrorAssert.Raises("NotImplementedError", "snip csv cannot read .xz files that use filter 0x03 yet", () => CompressedFile.DecompressXz(CompressedFixtures.SmallXzWithDelta));
        PythonErrorAssert.Raises("NotImplementedError", "snip csv cannot read .xz files that use filter 0x04 yet", () => CompressedFile.DecompressXz(CompressedFixtures.SmallXzWithX86));
    }

    [TestMethod]
    public void FromLzma_WindowTooLarge_IsCorruptDataAsNoFileCanReachIt()
    {
        CompressedInput input = new(new MemoryStream(CompressedFixtures.FarXz));
        CompressedDataException error = Assert.ThrowsExactly<CompressedDataException>(() => new XzDecoder(maximumWindowSize: 4096).DecodeStream(input).First());

        Assert.AreEqual(CompressedDataError.WindowTooLarge, error.Error);
        PythonErrorAssert.IsCorruptLzma(() => throw CompressedDataErrors.FromLzma(error));
    }
}
