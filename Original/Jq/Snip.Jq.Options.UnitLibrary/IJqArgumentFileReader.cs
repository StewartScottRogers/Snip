namespace Snip.Jq.Options;

/// <summary>
/// Reads the file named by <c>--slurpfile</c> or <c>--rawfile</c>, which jq-1.8.2 loads while it reads its options.
/// The Windows build opens it in text mode (CR LF becomes LF, Ctrl-Z ends it), so a reader on Windows gives the
/// bytes after that translation.
/// </summary>
public interface IJqArgumentFileReader
{
    /// <summary>Reads the whole file.</summary>
    /// <param name="path">The path as given on the command line.</param>
    /// <returns>The file's bytes, or why it could not be opened.</returns>
    JqArgumentFileContent Read(string path);
}
