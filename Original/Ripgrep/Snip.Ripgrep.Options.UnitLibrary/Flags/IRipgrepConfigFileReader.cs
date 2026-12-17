namespace Snip.Ripgrep.Options.Flags;

/// <summary>The file-system seam through which the <c>RIPGREP_CONFIG_PATH</c> file is read.</summary>
public interface IRipgrepConfigFileReader
{
    /// <summary>Reads the whole config file as text.</summary>
    /// <param name="path">The path <c>RIPGREP_CONFIG_PATH</c> holds.</param>
    /// <param name="contents">The file's text, when it was read.</param>
    /// <param name="errorText">When it was not, the OS error as ripgrep prints it, such as <c>The system cannot find the file specified. (os error 2)</c>.</param>
    /// <returns>Whether the file was read.</returns>
    bool TryReadAllText(string path, out string contents, out string errorText);
}
