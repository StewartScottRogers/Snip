using System.Text;

using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

[TestClass]
public sealed class LinuxBirthTimeTests
{
    private const uint Recorded = 0x800;

    private static readonly byte[] Path = Encoding.UTF8.GetBytes("a\0");

    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 0x100)]
    public void Read_RecordedBirthTime_GivesItAndFollowsTheLinkOnlyWhenAsked(bool followLink, int expectedFlags)
    {
        (int Directory, byte[] Path, int Flags, uint Mask) asked = default;

        DateTimeOffset? created = LinuxBirthTime.Read(Path, followLink, (directory, path, flags, mask, buffer) =>
        {
            asked = (directory, path, flags, mask);
            Fill(buffer, Recorded, 1_577_934_245, 123_456_700);
            return 0;
        });

        Assert.AreEqual(new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.Zero).AddTicks(1_234_567), created);
        Assert.AreEqual((-100, expectedFlags, Recorded), (asked.Directory, asked.Flags, asked.Mask));
        Assert.AreSame(Path, asked.Path);
    }

    [TestMethod]
    [DataRow(0u, 1_577_934_245L, DisplayName = "the file system records none")]
    [DataRow(Recorded, long.MinValue, DisplayName = "before any date")]
    [DataRow(Recorded, long.MaxValue, DisplayName = "after any date")]
    public void Read_NoBirthTimeToShow_IsNull(uint mask, long seconds)
    {
        DateTimeOffset? created = LinuxBirthTime.Read(Path, false, (_, _, _, _, buffer) =>
        {
            Fill(buffer, mask, seconds, 0);
            return 0;
        });

        Assert.IsNull(created);
    }

    [TestMethod]
    public void Read_RefusedCall_IsNull() =>
        Assert.IsNull(LinuxBirthTime.Read(Path, false, (_, _, _, _, buffer) =>
        {
            Fill(buffer, Recorded, 1, 0);
            return -1;
        }));

    [TestMethod]
    public void Read_CLibraryWithoutStatx_IsNull() =>
        Assert.IsNull(LinuxBirthTime.Read(Path, false, (_, _, _, _, _) => throw new EntryPointNotFoundException()));

    [TestMethod]
    public void Read_NoCLibraryOfThatName_IsNull() =>
        Assert.IsNull(LinuxBirthTime.Read(Path, false, (_, _, _, _, _) => throw new DllNotFoundException()));

    // On Windows there is no libc and on macOS no statx; on Linux no file has this name.
    [TestMethod]
    public void Read_MissingFileThroughTheCLibrary_IsNull() =>
        Assert.IsNull(LinuxBirthTime.Read(Encoding.UTF8.GetBytes("snip-no-such-file\0"), false));

    private static void Fill(byte[] buffer, uint mask, long seconds, uint nanoseconds)
    {
        BitConverter.TryWriteBytes(buffer.AsSpan(0), mask);
        BitConverter.TryWriteBytes(buffer.AsSpan(80), seconds);
        BitConverter.TryWriteBytes(buffer.AsSpan(88), nanoseconds);
    }
}
