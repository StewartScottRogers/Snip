using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>How a <c>.gz</c> file's members are read (CPython 3.14.11 <c>Lib/gzip.py</c> lines 478-623), and snip's limit on what they hold together.</summary>
[TestClass]
public sealed class GzipFileDecoderTests
{
    private const string Text = "a,b\n1,2\n";
    private const int DeflateMethod = 8;

    [TestMethod]
    public void Decompress_SeveralMembers_AreJoined()
    {
        Assert.AreEqual(Text, Decompress(Member(Text)));
        Assert.AreEqual(Text + "3,4\n" + Text, Decompress([.. Member(Text), .. Member("3,4\n"), .. Member(Text)]));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(500)]
    [DataRow(513)]
    [DataRow(1024)]
    [DataRow(100_000)]
    public void Decompress_MembersOfAnyLengthBeforeOthers_EndWhereTheirBodiesEnd(int length)
    {
        // Random text hardly compresses, so these bodies end at different places in the blocks the inflater is given.
        string text = RandomText(length);

        Assert.AreEqual(text + Text + text, Decompress([.. Member(text), .. Member(Text), .. Member(text)]));
    }

    [TestMethod]
    public void Decompress_ZeroPaddingAfterAMember_IsSkipped()
    {
        Assert.AreEqual(Text, Decompress([.. Member(Text), 0]));
        Assert.AreEqual(Text, Decompress([.. Member(Text), .. new byte[2000]]));
        Assert.AreEqual(Text + Text, Decompress([.. Member(Text), .. new byte[2000], .. Member(Text)]));
    }

    [TestMethod]
    [DataRow("x", "b'x'")]
    [DataRow("\n", "b'\\n'")]
    [DataRow("garbage", "b'ga'")]
    [DataRow("\0\0\0garbage", "b'ga'")]
    [DataRow("\u001F", "b'\\x1f'")]
    public void Decompress_OtherDataAfterAMember_IsBadGzipFile(string trailing, string shown)
    {
        IsBadGzipFile($"Not a gzipped file ({shown})", [.. Member(Text), .. Encoding.ASCII.GetBytes(trailing)]);
    }

    [TestMethod]
    public void Decompress_NoMember_IsEmptyOnlyForAnEmptyFile()
    {
        Assert.AreEqual(string.Empty, Decompress([]));
        IsBadGzipFile("Not a gzipped file (b'\\x00\\x00')", new byte[20]);
    }

    [TestMethod]
    public void Decompress_FileCutAnywhereInAMember_IsEofError()
    {
        byte[] first = Member(Text);
        byte[] later = Member(RandomText(300));
        for (int length = 2; length < later.Length; length++)
        {
            byte[] cut = later[..length];
            PythonErrorAssert.IsTruncated(() => Decompress(cut));
            PythonErrorAssert.IsTruncated(() => Decompress([.. first, .. cut]));
        }
    }

    [TestMethod]
    public void Decompress_OptionalHeaderFields_AreSkipped()
    {
        byte[] extra = [3, 0, 0, 1, 2];
        byte[] name = [.. "in.csv\0"u8];
        byte[] comment = [.. "text\0"u8];
        byte[] headerCrc = [0xAB, 0xCD];

        Assert.AreEqual(Text, Decompress(Member(Text, flags: 4, fields: extra)));
        Assert.AreEqual(Text, Decompress(Member(Text, flags: 8, fields: name)));
        Assert.AreEqual(Text, Decompress(Member(Text, flags: 16, fields: comment)));
        Assert.AreEqual(Text, Decompress(Member(Text, flags: 2, fields: headerCrc)));
        Assert.AreEqual(Text, Decompress(Member(Text, flags: 0xFF, fields: [.. extra, .. name, .. comment, .. headerCrc])));
    }

    [TestMethod]
    public void Decompress_HeaderFieldLongerThanTheFile_IsEofError()
    {
        PythonErrorAssert.IsTruncated(() => Decompress([0x1F, 0x8B, DeflateMethod, 4, 0, 0, 0, 0, 0, 0, 0xFF, 0xFF, 1]));
        PythonErrorAssert.IsTruncated(() => Decompress([0x1F, 0x8B, DeflateMethod, 8, 0, 0, 0, 0, 0, 0, .. "no end"u8]));
    }

    [TestMethod]
    public void Decompress_OtherCompressionMethod_IsBadGzipFile()
    {
        byte[] file = Member(Text);
        file[2] = 7;

        IsBadGzipFile("Unknown compression method", file);
    }

    [TestMethod]
    public void Decompress_WrongCrc_IsBadGzipFileWithBothInPythonsHex()
    {
        // CRC-32's published check value: that of "123456789" is cbf43926.
        byte[] file = Member("123456789");
        Assert.AreEqual("123456789", Decompress(file));
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(file.Length - 8), 0xAB);

        IsBadGzipFile("CRC check failed 0xab != 0xcbf43926", file);
        IsBadGzipFile("CRC check failed 0xab != 0xcbf43926", [.. Member(Text), .. file, .. Member(Text)]);
    }

    [TestMethod]
    [DataRow(0U)]
    [DataRow(9U)]
    [DataRow(uint.MaxValue)]
    public void Decompress_StoredLengthThatLies_IsBadGzipFileAndSizesNothing(uint storedLength)
    {
        byte[] file = Member(Text);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(file.Length - 4), storedLength);

        long before = GC.GetAllocatedBytesForCurrentThread();
        IsBadGzipFile("Incorrect length of data produced", file);

        Assert.IsLessThan(1_000_000L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [TestMethod]
    public void Decompress_ExactlyTheMaximum_IsRead()
    {
        byte[] file = [.. Member(Text), .. Member(Text)];

        Assert.HasCount(16, GzipFileDecoder.Decompress(file, 16));
        IsTooLong(15, file);
    }

    [TestMethod]
    public void Decompress_MembersTogetherLongerThanTheMaximum_IsMemoryError()
    {
        byte[] member = Member(Text);

        Assert.HasCount(1000, GzipFileDecoder.Decompress(Repeat(member, 125), 1000));
        IsTooLong(1000, Repeat(member, 126));
    }

    [TestMethod]
    public void Decompress_MemberLongerThanTheMaximum_IsMemoryErrorBeforeTheRestIsDecompressed()
    {
        const int Maximum = 1 << 20;
        byte[] file = Member(new string('0', 32 * Maximum));
        byte[] truncatedLater = file[..(file.Length / 2)];

        long before = GC.GetAllocatedBytesForCurrentThread();
        IsTooLong(Maximum, file);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // The buffer doubles up to the maximum, so all the buffers it ever had come to twice that.
        Assert.IsLessThan(3L * Maximum, allocated);
        IsTooLong(Maximum, truncatedLater);
        Assert.AreEqual("EOFError", ErrorType(truncatedLater, 32 * Maximum));
    }

    [TestMethod]
    public void Decompress_DamagedMember_IsItsErrorOnlyWhenReachedWithinTheMaximum()
    {
        byte[] member = Member(Text);
        byte[] corrupt = [.. member[..10], 0xFF];
        byte[] truncated = member[..^1];

        Assert.AreEqual("zlib.error", ErrorType([.. member, .. corrupt, .. member], 8));
        PythonErrorAssert.IsTruncated(() => GzipFileDecoder.Decompress([.. member, .. truncated], 16));
        IsTooLong(8, [.. member, .. member, .. corrupt]);
        IsTooLong(8, [.. member, .. member, .. truncated]);
    }

    [TestMethod]
    public void Decompress_VeryManyEmptyMembers_IsEmptyWithoutMemoryForEach()
    {
        const int Members = 50_000;
        byte[] file = Repeat(Member(string.Empty), Members);

        long before = GC.GetAllocatedBytesForCurrentThread();
        byte[] text = GzipFileDecoder.Decompress(file, 0);

        Assert.IsEmpty(text);
        Assert.IsLessThan(2000L * Members, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [TestMethod]
    public void GzipMemberBody_CannotSeek_SoAnInflaterLeavesItsPosition()
    {
        using GzipMemberBody body = new(new byte[4], 1, 4);

        Assert.IsFalse(body.CanSeek);
        Assert.AreEqual(1, body.FilePosition);
    }

    private static string Decompress(byte[] file) => Encoding.ASCII.GetString(CompressedFile.DecompressGzip(file));

    private static void IsBadGzipFile(string message, byte[] file) => PythonErrorAssert.Raises("gzip.BadGzipFile", message, () => Decompress(file));

    private static void IsTooLong(int maximum, byte[] file) =>
        PythonErrorAssert.Raises("MemoryError", $"the decompressed file is longer than {maximum} bytes", () => GzipFileDecoder.Decompress(file, maximum));

    private static string ErrorType(byte[] file, int maximum) =>
        Assert.ThrowsExactly<Agate.Csv.PythonException>(() => GzipFileDecoder.Decompress(file, maximum)).TypeName;

    private static byte[] Repeat(byte[] member, int count) => [.. Enumerable.Repeat(member, count).SelectMany(bytes => bytes)];

    private static string RandomText(int length)
    {
        Random random = new(length);
        return string.Create(length, random, (characters, source) =>
        {
            for (int index = 0; index < characters.Length; index++)
            {
                characters[index] = (char)source.Next(' ', '~');
            }
        });
    }

    /// <summary>A member as .NET's own gzip writer makes it, with header fields put in by hand.</summary>
    private static byte[] Member(string text, byte flags = 0, params byte[] fields)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            // Without a flush, .NET writes no member at all for empty text.
            gzip.Write(Encoding.ASCII.GetBytes(text));
            gzip.Flush();
        }

        byte[] member = compressed.ToArray();
        if (member.Length == 0)
        {
            return [0x1F, 0x8B, DeflateMethod, 0, 0, 0, 0, 0, 0, 0xFF, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        }

        return [.. member[..3], flags, .. member[4..10], .. fields, .. member[10..]];
    }
}
