namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// How the platform treats Babel's <c>locale-data</c> directory, the seam between <c>localedata.py</c> and the
/// operating system: Windows refuses reserved file names and resolves <c>\</c> and a drive in a path, and the file
/// systems of Windows and macOS find <c>DE.dat</c> for <c>de.dat</c> where Linux's do not.
/// </summary>
/// <param name="IsWindows">Whether <c>sys.platform == "win32"</c> (reserved names, <c>ntpath</c>).</param>
/// <param name="IgnoresCase">Whether <c>os.path.exists</c> and <c>open</c> ignore the case of a file name.</param>
public sealed record BabelLocaleDataDirectory(bool IsWindows, bool IgnoresCase)
{
    /// <summary>Gets the directory as the running platform treats it.</summary>
    public static BabelLocaleDataDirectory Current { get; } =
        new(OperatingSystem.IsWindows(), OperatingSystem.IsWindows() | OperatingSystem.IsMacOS());
}
