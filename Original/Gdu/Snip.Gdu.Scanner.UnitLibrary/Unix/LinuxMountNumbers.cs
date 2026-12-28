using System.Collections.ObjectModel;
using System.Globalization;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>Reads which device is mounted where from <c>/proc/self/mountinfo</c>, as gdu does, without asking the mount itself, which may never answer.</summary>
internal static class LinuxMountNumbers
{
    /// <summary>Linux's mount table.</summary>
    public const string TablePath = "/proc/self/mountinfo";

    /// <summary>Reads each mount point's device number; a later line covers an earlier one for the same directory.</summary>
    /// <param name="tablePath">The mount table's path.</param>
    /// <returns>The numbers by mount point; none where the table cannot be read, as on Windows and macOS.</returns>
    public static IReadOnlyDictionary<string, ulong> Read(string tablePath)
    {
        string[] lines;
        try
        {
            lines = File.ReadAllLines(tablePath);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return ReadOnlyDictionary<string, ulong>.Empty;
        }

        Dictionary<string, ulong> numbers = new(StringComparer.Ordinal);
        foreach (string line in lines)
        {
            // The mount's id, its parent's, the device number, the root and the mount point.
            string[] fields = line.Split(' ');
            if (fields.Length > 4 && NumberOf(fields[2]) is { } number)
            {
                // gdu undoes the kernel's escape of a space alone.
                numbers[fields[4].Replace(@"\040", " ", StringComparison.Ordinal)] = number;
            }
        }

        return numbers;
    }

    /// <summary>Puts a table's <c>major:minor</c> into the one number a file's status has (Go's <c>unix.Mkdev</c>).</summary>
    /// <param name="field">The table's device field.</param>
    /// <returns>The number, or <see langword="null"/> when the field is none.</returns>
    public static ulong? NumberOf(string field)
    {
        string[] parts = field.Split(':');
        return parts.Length == 2
            && uint.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out uint major)
            && uint.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out uint minor)
            ? ((ulong)(major & 0xFFFFF000) << 32) | ((ulong)(major & 0xFFF) << 8) | ((ulong)(minor & 0xFFFFFF00) << 12) | (minor & 0xFF)
            : null;
    }
}
