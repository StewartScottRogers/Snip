using System.Runtime.InteropServices;

namespace Snip.Gdu.Report.Json;

/// <summary>Reads the numbers of an imported entry as gdu's jsonFloat and jsonUint do: a member that is not a JSON number, or out of range, is absent.</summary>
internal static class ImportedNumbers
{
    private const long EarliestUnixSeconds = -62135596800;

    private const long LatestUnixSeconds = 253402300799;

    /// <summary>Reads a member as a float64 truncated to int64.</summary>
    public static long? Integer(Dictionary<string, object?> map, string key) =>
        map.GetValueOrDefault(key) is GoJsonNumber number && number.TryGetFloat(out double value)
            ? GoJsonNumber.Truncate(value, RuntimeInformation.ProcessArchitecture)
            : null;

    /// <summary>Reads a member as an unsigned integer.</summary>
    public static ulong? Unsigned(Dictionary<string, object?> map, string key) =>
        map.GetValueOrDefault(key) is GoJsonNumber number && number.TryGetUnsigned(RuntimeInformation.ProcessArchitecture, out ulong value) ? value : null;

    /// <summary>Reads <c>mtime</c> as Unix seconds; absent, or outside the years 1 to 9999, it is the zero time gdu leaves out of an export.</summary>
    public static DateTimeOffset ModificationTime(Dictionary<string, object?> map) =>
        Integer(map, "mtime") is long seconds and >= EarliestUnixSeconds and <= LatestUnixSeconds
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : default;
}
