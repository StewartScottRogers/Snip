namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// Finds the zone <c>TZ</c> names, as the C library of jq's Linux or macOS build does: the zone file of that name, or
/// else the string read as a POSIX zone.
/// </summary>
internal static class JqLocalZone
{
    private const string SystemZoneFile = "/etc/localtime";

    private const string UsualFolder = "/usr/share/zoneinfo";

    private static readonly Func<string, JqUnixZone?> ReadGlibcZone = JqGlibcZoneText.Parse;

    private static readonly Func<string, JqUnixZone?> ReadAppleZone = JqAppleZoneText.Parse;

    /// <summary>Finds glibc's zone. <c>TZDIR</c> replaces the database's folder; an empty <c>TZ</c> names the file <c>Universal</c>.</summary>
    /// <param name="variable">The value of <c>TZ</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="source">Where zone files are.</param>
    /// <returns>The zone, or <see langword="null"/> when <c>TZ</c> is unset and the system's file cannot be read.</returns>
    public static JqUnixZone? OfGlibc(string? variable, JqZoneSource source)
    {
        if (variable is null)
        {
            return ZoneIn(source, SystemZoneFile, ReadGlibcZone);
        }

        string name = variable.Length == 0 ? "Universal" : WithoutColon(variable);
        return name.Length == 0 ? JqPosixZone.Fixed("UTC", 0) : NamedByGlibc(name, source);
    }

    private static JqUnixZone NamedByGlibc(string name, JqZoneSource source)
    {
        string folder = string.IsNullOrEmpty(source.FolderVariable) ? UsualFolder : source.FolderVariable;
        return ZoneIn(source, PathOf(name, folder), ReadGlibcZone) ?? (JqUnixZone)JqGlibcZoneText.Parse(name);
    }
    /// <summary>
    /// Finds the zone of Apple's Libc, after its published source and not yet measured: <c>TZDIR</c> is not read, and
    /// what is neither a file nor a whole POSIX string, or is such a string after a colon, is UTC.
    /// </summary>
    /// <param name="variable">The value of <c>TZ</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="source">Where zone files are.</param>
    /// <returns>The zone, or <see langword="null"/> when <c>TZ</c> is unset and the system's file cannot be read.</returns>
    public static JqUnixZone? OfApple(string? variable, JqZoneSource source)
    {
        if (variable is null)
        {
            return ZoneIn(source, SystemZoneFile, ReadAppleZone);
        }

        string name = WithoutColon(variable);
        JqUnixZone? zone = (JqUnixZone?)FileNamedByApple(name, source) ?? StringReadByApple(variable);
        return zone ?? JqPosixZone.Fixed("UTC", 0);
    }

    private static JqTzifZone? FileNamedByApple(string name, JqZoneSource source) =>
        name.Length == 0 ? null : ZoneIn(source, PathOf(name, UsualFolder), ReadAppleZone);

    /// <summary>After a colon, <c>TZ</c> only names a file.</summary>
    private static JqPosixZone? StringReadByApple(string variable) => variable.StartsWith(':') ? null : JqAppleZoneText.Parse(variable);
    private static string WithoutColon(string variable) => variable.StartsWith(':') ? variable[1..] : variable;

    private static string PathOf(string name, string folder) => name.StartsWith('/') ? name : folder + "/" + name;

    private static JqTzifZone? ZoneIn(JqZoneSource source, string path, Func<string, JqUnixZone?> readClosing) =>
        source.ReadFile(path) is { } file ? JqTzifZone.Parse(file, readClosing) : null;
}
