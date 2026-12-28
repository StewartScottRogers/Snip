using Snip.Bat.Themes.Selection;

namespace Snip.Bat.ColourSchemes;

/// <summary>Reads macOS's appearance from the user's global preferences, bat 0.27.0's <c>color_scheme_from_system</c>:
/// <c>AppleInterfaceStyle</c> is <c>Dark</c> under the dark appearance and absent under the light one. The file is untrusted:
/// one that is missing, too large or no property list with a dictionary tells nothing (ADR-0539).</summary>
internal static class MacAppearance
{
    /// <summary>The largest preferences file read; a larger one tells nothing.</summary>
    internal const int LargestFile = 16 * 1024 * 1024;

    /// <summary>Reads the colour scheme of the system appearance.</summary>
    /// <param name="home">The user's home directory, or <see langword="null"/> when there is none.</param>
    /// <returns>The colour scheme, or <see langword="null"/> when the preferences cannot be read.</returns>
    public static ColourScheme? ReadColourScheme(string? home)
    {
        byte[]? file = home is null ? null : ReadFile(Path.Combine(home, "Library", "Preferences", ".GlobalPreferences.plist"));
        return file is null ? null : ColourSchemeOf(file);
    }

    /// <summary>The colour scheme a preferences file's content gives.</summary>
    /// <param name="file">The content, a binary or XML property list.</param>
    /// <returns>The colour scheme, or <see langword="null"/> when the content is unreadable.</returns>
    internal static ColourScheme? ColourSchemeOf(byte[] file)
    {
        AppearanceStyle? read = file.AsSpan().StartsWith("bplist00"u8) ? BinaryPreferencesReader.Read(file) : XmlPreferencesReader.Read(file);
        if (read is not AppearanceStyle style)
        {
            return null;
        }

        return style.Value == "Dark" ? ColourScheme.Dark : ColourScheme.Light;
    }

    // The length is asked before the file is opened: a FIFO or a device has none, and opening one could wait for ever.
    private static byte[]? ReadFile(string path)
    {
        try
        {
            FileInfo file = new(path);
            if (!file.Exists || file.Length is <= 0 or > LargestFile)
            {
                return null;
            }

            using FileStream stream = file.OpenRead();
            byte[] content = new byte[file.Length];
            stream.ReadExactly(content);
            return content;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }
}
