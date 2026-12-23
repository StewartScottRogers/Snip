using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>
/// Where the fields gdu reads sit in a C library's <c>struct stat</c>, which differs between Linux on x86-64, Linux on
/// the 64-bit architectures that share the kernel's generic layout, and macOS (ADR-0142).
/// </summary>
/// <param name="Name">The layout's name, for test messages.</param>
/// <param name="DeviceOffset">Where <c>st_dev</c> starts.</param>
/// <param name="DeviceWidth">How many bytes <c>st_dev</c> takes (4 or 8).</param>
/// <param name="InodeOffset">Where the 8-byte <c>st_ino</c> starts.</param>
/// <param name="LinkCountOffset">Where <c>st_nlink</c> starts.</param>
/// <param name="LinkCountWidth">How many bytes <c>st_nlink</c> takes (2, 4 or 8).</param>
/// <param name="SizeOffset">Where the 8-byte <c>st_size</c> starts.</param>
/// <param name="BlocksOffset">Where the 8-byte <c>st_blocks</c> starts.</param>
/// <param name="ModeOffset">Where <c>st_mode</c> starts.</param>
/// <param name="ModeWidth">How many bytes <c>st_mode</c> takes (2 or 4).</param>
/// <param name="FlagsOffset">Where macOS's 4-byte <c>st_flags</c> starts, or <see langword="null"/> on Linux, which has none.</param>
/// <param name="ModificationTimeOffset">Where <c>st_mtim</c> starts: 8 bytes of seconds, then 8 of nanoseconds.</param>
/// <param name="Functions">The functions that fill this layout, the first that the C library exports being the one used.</param>
internal sealed record StatLayout(
    string Name,
    int DeviceOffset,
    int DeviceWidth,
    int InodeOffset,
    int LinkCountOffset,
    int LinkCountWidth,
    int SizeOffset,
    int BlocksOffset,
    int ModeOffset,
    int ModeWidth,
    int? FlagsOffset,
    int ModificationTimeOffset,
    IReadOnlyList<LStatFunction> Functions)
{
    /// <summary>A buffer this long holds every layout here (the largest is 144 bytes) with room to spare.</summary>
    public const int BufferLength = 256;

    private static readonly HashSet<Architecture> GenericLinuxArchitectures = [Architecture.Arm64, Architecture.RiscV64, Architecture.LoongArch64];

    /// <summary>Gets glibc's layout on Linux x86-64 (144 bytes).</summary>
    public static StatLayout LinuxX64 { get; } =
        new("linux-x64", 0, 8, 8, 16, 8, 48, 64, 24, 4, null, 88, [LStatFunction.LinuxLStat, LStatFunction.LinuxLegacyLStatVersion1]);

    /// <summary>Gets the kernel's generic layout on Linux Arm64, RISC-V 64 and LoongArch64 (128 bytes).</summary>
    public static StatLayout LinuxGeneric64 { get; } =
        new("linux-generic64", 0, 8, 8, 20, 4, 48, 64, 16, 4, null, 88, [LStatFunction.LinuxLStat, LStatFunction.LinuxLegacyLStatVersion0]);

    /// <summary>Gets macOS's 64-bit inode layout on Apple silicon (144 bytes).</summary>
    public static StatLayout MacArm64 { get; } = Mac("osx-arm64", LStatFunction.MacLStat);

    /// <summary>Gets macOS's 64-bit inode layout on Intel (144 bytes), filled by <c>lstat$INODE64</c>.</summary>
    public static StatLayout MacX64 { get; } = Mac("osx-x64", LStatFunction.MacLStatInode64);

    /// <summary>Chooses the layout for a platform and processor.</summary>
    /// <param name="linux">Whether the system is Linux.</param>
    /// <param name="macOS">Whether the system is macOS.</param>
    /// <param name="architecture">The process's processor architecture.</param>
    /// <returns>The layout, or <see langword="null"/> where none is known (Windows, 32-bit and other processors).</returns>
    public static StatLayout? For(bool linux, bool macOS, Architecture architecture) =>
        linux ? ForLinux(architecture) : macOS ? ForMac(architecture) : null;

    /// <summary>Reads the fields gdu uses from a filled <c>struct stat</c>; every supported processor is little-endian.</summary>
    /// <param name="buffer">The structure's bytes, at least as long as the layout.</param>
    /// <returns>The status.</returns>
    public UnixFileStatus Decode(ReadOnlySpan<byte> buffer) => new(
        ReadUnsigned(buffer, DeviceOffset, DeviceWidth),
        BinaryPrimitives.ReadUInt64LittleEndian(buffer[InodeOffset..]),
        (long)ReadUnsigned(buffer, LinkCountOffset, LinkCountWidth),
        BinaryPrimitives.ReadInt64LittleEndian(buffer[SizeOffset..]),
        BinaryPrimitives.ReadInt64LittleEndian(buffer[BlocksOffset..]))
    {
        ModificationSeconds = BinaryPrimitives.ReadInt64LittleEndian(buffer[ModificationTimeOffset..]),
        ModificationNanoseconds = BinaryPrimitives.ReadInt64LittleEndian(buffer[(ModificationTimeOffset + 8)..]),
        Mode = (uint)ReadUnsigned(buffer, ModeOffset, ModeWidth),
        Flags = FlagsOffset is int offset ? BinaryPrimitives.ReadUInt32LittleEndian(buffer[offset..]) : 0,
    };

    private static StatLayout? ForLinux(Architecture architecture) =>
        architecture == Architecture.X64 ? LinuxX64
        : GenericLinuxArchitectures.Contains(architecture) ? LinuxGeneric64
        : null;

    private static StatLayout? ForMac(Architecture architecture) => architecture switch
    {
        Architecture.Arm64 => MacArm64,
        Architecture.X64 => MacX64,
        _ => null,
    };

    private static StatLayout Mac(string name, LStatFunction function) => new(name, 0, 4, 8, 6, 2, 96, 104, 4, 2, 116, 48, [function]);

    private static ulong ReadUnsigned(ReadOnlySpan<byte> buffer, int offset, int width) => width switch
    {
        2 => BinaryPrimitives.ReadUInt16LittleEndian(buffer[offset..]),
        4 => BinaryPrimitives.ReadUInt32LittleEndian(buffer[offset..]),
        _ => BinaryPrimitives.ReadUInt64LittleEndian(buffer[offset..]),
    };
}
