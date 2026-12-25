using System.Runtime.InteropServices;

namespace Snip.Gdu.Scanner.Windows;

/// <summary>Asks Windows how many bytes a compressed or sparse file occupies, by its path.</summary>
internal static class SizeOnDisk
{
    private const uint InvalidFileSize = 0xFFFFFFFF;

    /// <summary>Finds the bytes the file at a path occupies.</summary>
    /// <param name="fullPath">
    /// The absolute path. It is asked for as it is, so a name such as <c>NUL</c>, or one that ends in a dot or a space, is the file of that
    /// name; gdu asks for the device, or for the file named without the end (BL-918).
    /// </param>
    /// <returns>The bytes, or <see langword="null"/> when the file is gone or Windows does not say.</returns>
    public static long? Find(string fullPath)
    {
        uint low = GetCompressedFileSizeW(MountPoints.Verbatim(fullPath), out uint high);
        return IsFailure(low, Marshal.GetLastPInvokeError()) ? null : Join(high, low);
    }

    /// <summary>Tells a failure from a size whose low half happens to be the same number.</summary>
    /// <param name="low">The low half of the size, as Windows gave it.</param>
    /// <param name="error">The error Windows left, or 0.</param>
    internal static bool IsFailure(uint low, int error) => low == InvalidFileSize && error != 0;

    /// <summary>Joins the two halves of a size.</summary>
    /// <param name="high">The high half: how many times 4 GiB.</param>
    /// <param name="low">The low half.</param>
    internal static long Join(uint high, uint low) => ((long)high << 32) | low;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint GetCompressedFileSizeW(string path, out uint high);
}
